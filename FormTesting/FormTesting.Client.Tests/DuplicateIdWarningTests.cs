using System.Linq.Expressions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace FormTesting.Client.Tests;

/// <summary>
/// Controls repeated per row bind <c>row.Name</c> on different model instances, so every row resolves to
/// <c>id="Name"</c> and each row's label/ARIA references point at row 1. <see cref="FormOptions"/> warns
/// when a second live control registers an id another control (bound to a different field) already
/// owns -- and must stay quiet for a control moving its own id and the page + modal pairing.
/// </summary>
public sealed class DuplicateIdWarningTests : BunitContext
{
    readonly LogSink _logs = new();

    public DuplicateIdWarningTests() => Services.AddSingleton<ILoggerFactory>(_logs);

    IReadOnlyList<LogEntry> Warnings => _logs.Entries.Where(e => e.Category == "WssBlazorControls.DuplicateId").ToList();

    static void AddName(RenderTreeBuilder b, PersonModel row, string? idPrefix = null)
    {
        Expression<Func<string>> field = () => row.Name;
        b.OpenComponent<EditString>(0);
        b.AddAttribute(1, "Value", row.Name);
        b.AddAttribute(2, "ValueExpression", field);
        if (idPrefix is not null)
            b.AddAttribute(3, "IdPrefix", idPrefix);
        b.CloseComponent();
    }

    static void AddGroup(RenderTreeBuilder b, FormGroupOptions group, RenderFragment content)
    {
        b.OpenComponent<CascadingValue<FormGroupOptions>>(10);
        b.AddAttribute(11, "Value", group);
        b.AddAttribute(12, "ChildContent", content);
        b.CloseComponent();
    }

    readonly object _formModel = new();

    // <EditForm><CascadingValue FormOptions>{children}</CascadingValue></EditForm>. Re-render through
    // Rerender, which re-invokes children, so a test can flip the closure's state between renders.
    IRenderedComponent<EditForm> RenderForm(FormOptions formOptions, RenderFragment children) =>
        Render<EditForm>(ps => ps
            .Add(f => f.Model, _formModel)
            .Add(f => f.ChildContent, _ => b =>
            {
                b.OpenComponent<CascadingValue<FormOptions>>(0);
                b.AddAttribute(1, "Value", formOptions);
                b.AddAttribute(2, "ChildContent", children);
                b.CloseComponent();
            }));

    void Rerender(IRenderedComponent<EditForm> cut) => cut.Render(ps => ps.Add(f => f.Model, _formModel));

    [Fact]
    public void Unscoped_rows_warn_once_naming_the_id_and_the_fix()
    {
        List<PersonModel> rows = [new() { Name = "a" }, new() { Name = "b" }, new() { Name = "c" }];

        var cut = RenderForm(new FormOptions(), b =>
        {
            foreach (var row in rows)
                AddName(b, row);
        });

        Assert.Equal(3, cut.FindAll("input#Name").Count); // the collision itself
        var warning = Assert.Single(Warnings);
        Assert.Equal(LogLevel.Warning, warning.Level);
        Assert.Contains("\"Name\"", warning.Message);
        Assert.Contains("EditString bound to PersonModel.Name", warning.Message);
        Assert.Contains("FormGroupOptions", warning.Message);
    }

    [Fact]
    public void Rows_scoped_per_instance_do_not_warn()
    {
        List<(PersonModel Row, FormGroupOptions Group)> rows =
        [
            (new() { Name = "a" }, new() { Name = Guid.NewGuid().ToString("N")[..8] }),
            (new() { Name = "b" }, new() { Name = Guid.NewGuid().ToString("N")[..8] }),
        ];

        var cut = RenderForm(new FormOptions(), b =>
        {
            foreach (var (row, group) in rows)
                AddGroup(b, group, inner => AddName(inner, row));
        });

        Assert.Equal(2, cut.FindAll("input.edit-string-input").Select(i => i.Id).Distinct().Count());
        Assert.Empty(Warnings);
    }

    [Fact]
    public void For_loop_rows_with_a_copied_index_warn()
    {
        List<PersonModel> rows = [new(), new()];

        RenderForm(new FormOptions(), b =>
        {
            for (var i = 0; i < rows.Count; i++)
            {
                var row = i; // what `@bind-Value="rows[row].Name"` after `var row = i;` compiles to
                Expression<Func<string>> field = () => rows[row].Name;
                b.OpenComponent<EditString>(0);
                b.AddAttribute(1, "Value", rows[row].Name);
                b.AddAttribute(2, "ValueExpression", field);
                b.CloseComponent();
            }
        });

        Assert.Contains("\"Name\"", Assert.Single(Warnings).Message);
    }

    [Fact]
    public void For_loop_rows_capturing_the_loop_variable_fail_loudly()
    {
        List<PersonModel> rows = [new(), new()];

        var ex = Record.Exception(() => RenderForm(new FormOptions(), b =>
        {
            for (var i = 0; i < rows.Count; i++)
            {
                Expression<Func<string>> field = () => rows[i].Name; // i == Count by the time it is read
                b.OpenComponent<EditString>(0);
                b.AddAttribute(1, "Value", rows[i].Name);
                b.AddAttribute(2, "ValueExpression", field);
                b.CloseComponent();
            }
        }));

        Assert.IsType<ArgumentOutOfRangeException>(ex);
    }

    [Fact]
    public void List_control_rows_warn_too()
    {
        List<PersonModel> rows = [new(), new()];

        RenderForm(new FormOptions(), b =>
        {
            foreach (var row in rows)
            {
                Expression<Func<List<string>>> field = () => row.Tags;
                b.OpenComponent<EditCheckedStringList>(0);
                b.AddAttribute(1, "Value", row.Tags);
                b.AddAttribute(2, "ValueExpression", field);
                b.AddAttribute(3, "Options", new List<string> { "x" });
                b.CloseComponent();
            }
        });

        Assert.Contains("\"Tags\"", Assert.Single(Warnings).Message);
    }

    [Fact]
    public void A_control_changing_its_own_id_does_not_warn_and_frees_the_old_one()
    {
        PersonModel row = new(), other = new();
        var idPrefix = "a";
        var showOther = false;
        var cut = RenderForm(new FormOptions(), b =>
        {
            AddName(b, row, idPrefix);
            if (showOther) AddName(b, other, "a");
        });

        idPrefix = "b";
        Rerender(cut);
        showOther = true; // takes the id the first control just vacated
        Rerender(cut);

        Assert.NotNull(cut.Find("input#b-Name"));
        Assert.NotNull(cut.Find("input#a-Name"));
        Assert.Empty(Warnings);
    }

    [Fact]
    public void A_control_changing_its_id_onto_another_controls_id_warns()
    {
        PersonModel first = new(), second = new();
        var secondPrefix = "y";
        var cut = RenderForm(new FormOptions(), b =>
        {
            AddName(b, first, "x");
            AddName(b, second, secondPrefix);
        });
        Assert.Empty(Warnings);

        secondPrefix = "x";
        Rerender(cut);
        Assert.Equal(2, cut.FindAll("input#x-Name").Count);

        Assert.Contains("\"x-Name\"", Assert.Single(Warnings).Message);
    }

    [Fact]
    public void Modal_over_a_page_field_does_not_warn()
    {
        // The page-section + edit-modal pairing: both bind the SAME field, the modal registers last and
        // wins FieldIds, and closing it hands the entry back. Same field never counts as a duplicate.
        var model = new PersonModel();
        var showModal = true;
        var cut = RenderForm(new FormOptions(), b =>
        {
            AddName(b, model);
            if (showModal)
                AddName(b, model, "modal");
        });

        showModal = false;
        Rerender(cut);

        Assert.Empty(Warnings);
    }

    [Fact]
    public void Two_controls_bound_to_the_same_field_do_not_warn()
    {
        var model = new PersonModel();
        RenderForm(new FormOptions(), b =>
        {
            AddName(b, model);
            AddName(b, model);
        });

        Assert.Empty(Warnings);
    }

    [Fact]
    public void A_disposed_control_releases_its_id()
    {
        PersonModel first = new(), second = new();
        bool showFirst = true, showSecond = false;
        var cut = RenderForm(new FormOptions(), b =>
        {
            if (showFirst) AddName(b, first);
            if (showSecond) AddName(b, second);
        });

        showFirst = false;
        Rerender(cut);
        showSecond = true;
        Rerender(cut);

        Assert.NotNull(cut.Find("input#Name"));
        Assert.Empty(Warnings);
    }

    [Fact]
    public void FormOptions_WarnOnDuplicateIds_false_silences_it()
    {
        PersonModel first = new(), second = new();
        RenderForm(new FormOptions { WarnOnDuplicateIds = false }, b =>
        {
            AddName(b, first);
            AddName(b, second);
        });

        Assert.Empty(Warnings);
    }

    [Fact]
    public void FormDefaults_WarnOnDuplicateIds_false_silences_it_unless_the_form_opts_back_in()
    {
        PersonModel first = new(), second = new();
        RenderFragment Wrapped(FormOptions formOptions) => b =>
        {
            b.OpenComponent<FormDefaults>(0);
            b.AddAttribute(1, "WarnOnDuplicateIds", false);
            b.AddAttribute(2, "ChildContent", WithForm(new object(), formOptions, inner =>
            {
                AddName(inner, first);
                AddName(inner, second);
            }));
            b.CloseComponent();
        };

        Render(Wrapped(new FormOptions()));
        Assert.Empty(Warnings);

        Render(Wrapped(new FormOptions { WarnOnDuplicateIds = true }));
        Assert.Single(Warnings);
    }

    [Fact]
    public void Controls_outside_a_FormOptions_cascade_are_not_checked()
    {
        // Documented gap: FormOptions is the registry, so with no cascade there is nothing to compare against.
        PersonModel first = new(), second = new();
        Render(WithForm(new object(), b =>
        {
            AddName(b, first);
            AddName(b, second);
        }));

        Assert.Empty(Warnings);
    }

    sealed record LogEntry(string Category, LogLevel Level, string Message);

    sealed class LogSink : ILoggerFactory
    {
        public List<LogEntry> Entries { get; } = [];
        public ILogger CreateLogger(string categoryName) => new Logger(categoryName, Entries);
        public void AddProvider(ILoggerProvider provider) { }
        public void Dispose() { }

        sealed class Logger(string category, List<LogEntry> entries) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
            public bool IsEnabled(LogLevel logLevel) => true;
            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
                Func<TState, Exception?, string> formatter) => entries.Add(new(category, logLevel, formatter(state, exception)));
        }
    }
}
