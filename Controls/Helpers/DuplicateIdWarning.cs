using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Controls.Helpers;

/// <summary> What a registering control supplies for duplicate-id reporting. Internal (implemented
/// explicitly) so the control bases' public surface is unchanged. </summary>
internal interface IFieldRegistrant
{
    /// <summary> The container, not <c>ILoggerFactory</c>: an <c>[Inject]</c> of a missing service throws
    /// at render, and a bare HtmlRenderer may register no logging (see FormDefaults' same choice). </summary>
    IServiceProvider? Services { get; }

    FormDefaults? FormDefaults { get; }
}

/// <summary> Logs the "two live controls render the same element id" warning that
/// <see cref="FormOptions.RegisterFieldAndFindDuplicate"/> detects. </summary>
static partial class DuplicateIdWarning
{
    /// <summary> Logger category, so consumers can filter or silence the warning through logging config. </summary>
    public const string Category = "WssBlazorControls.DuplicateId";

    public static void Report(FormOptions formOptions, string id, FieldIdentifier field, FieldIdentifier otherField, object owner)
    {
        if (owner is not IFieldRegistrant registrant)
            return;
        if (!(formOptions.WarnOnDuplicateIds ?? registrant.FormDefaults?.EffectiveWarnOnDuplicateIds ?? true))
            return;
        if (registrant.Services?.GetService<ILoggerFactory>()?.CreateLogger(Category) is not { } logger)
            return;
        if (!logger.IsEnabled(LogLevel.Warning) || !formOptions.TryMarkDuplicateReported(id))
            return;

        Log(logger, id, EditControlInit.ControlName(owner), Describe(field), Describe(otherField));
    }

    static string Describe(FieldIdentifier field) => $"{field.Model.GetType().Name}.{field.FieldName}";

    [LoggerMessage(EventId = 1001, Level = LogLevel.Warning, Message =
        "Duplicate element id \"{Id}\": {Control} bound to {Field} renders the same id as another control in this form " +
        "(bound to {OtherField}), so its label, ARIA references and validation-summary link resolve to the other element. " +
        "If the control repeats per row, cascade a FormGroupOptions around each row whose Name is minted once per row " +
        "instance (e.g. a short Guid in the row component), not the loop index or entity id; otherwise set IdPrefix or Id. " +
        "Silence with WarnOnDuplicateIds=false on FormDefaults or FormOptions.")]
    static partial void Log(ILogger logger, string id, string control, string field, string otherField);
}
