namespace Controls;

/// <summary>
/// Render-tree-scoped defaults for the Edit* controls (plus the UI-kit <c>Table</c>'s
/// <c>UseStyledCheckbox</c>, the RCL's lazy-JS asset base, and each control's <see cref="UpdateTrigger"/>,
/// none of which has a <see cref="FormOptions"/> counterpart). Wrap an app root (or each micro-frontend's root) in this
/// component to set defaults for everything underneath it, instead of using the process-wide statics
/// on <see cref="FormOptions"/> — on Blazor Server every circuit shares those statics, and in MFE
/// hosts the composition root may not be yours to configure. Intended as set-once root configuration
/// (the cascade is fixed); resolution per setting: <see cref="FormOptions"/> instance value → this
/// component → the <see cref="FormOptions"/> static (or, for settings with no <see cref="FormOptions"/>
/// counterpart, the built-in default). Nesting chains per property: a setting an inner instance leaves
/// null falls through to the enclosing <see cref="FormDefaults"/> (host page defaults + MFE-root
/// overrides compose) before reaching that final fallback.
/// </summary>
public partial class FormDefaults
{
    // The enclosing FormDefaults when nested. An inner instance must not shadow the outer one
    // whole-hog — each unset property falls through to it (see the Effective* accessors).
    [CascadingParameter] FormDefaults? Outer { get; set; }

    /// <summary> Default for <see cref="FormOptions.IsRequiredStarHidden"/> when the form doesn't set it.
    /// Null falls through to any enclosing <see cref="FormDefaults"/>, then to
    /// <see cref="FormOptions.DefaultIsRequiredStarHidden"/>. </summary>
    [Parameter] public bool? IsRequiredStarHidden { get; set; }

    /// <summary> Default for <see cref="FormOptions.ShowFieldNameInValidation"/> when the form doesn't set it.
    /// Null falls through to any enclosing <see cref="FormDefaults"/>, then to
    /// <see cref="FormOptions.DefaultShowFieldNameInValidation"/>. </summary>
    [Parameter] public bool? ShowFieldNameInValidation { get; set; }

    /// <summary> Default for <see cref="FormOptions.UseStyledCheckbox"/> when the form doesn't set it —
    /// also read directly by the UI-kit <c>Table</c> (which has no <see cref="FormOptions"/> of its own).
    /// Null falls through to any enclosing <see cref="FormDefaults"/>, then to
    /// <see cref="FormOptions.DefaultUseStyledCheckbox"/>. </summary>
    [Parameter] public bool? UseStyledCheckbox { get; set; }

    /// <summary> <see cref="IsRequiredStarHidden"/> resolved through the chain of enclosing
    /// <see cref="FormDefaults"/> instances. Null only when no instance in the chain sets it. </summary>
    public bool? EffectiveIsRequiredStarHidden => IsRequiredStarHidden ?? Outer?.EffectiveIsRequiredStarHidden;

    /// <summary> <see cref="ShowFieldNameInValidation"/> resolved through the chain of enclosing
    /// <see cref="FormDefaults"/> instances. Null only when no instance in the chain sets it. </summary>
    public bool? EffectiveShowFieldNameInValidation => ShowFieldNameInValidation ?? Outer?.EffectiveShowFieldNameInValidation;

    /// <summary> <see cref="UseStyledCheckbox"/> resolved through the chain of enclosing
    /// <see cref="FormDefaults"/> instances. Null only when no instance in the chain sets it. </summary>
    public bool? EffectiveUseStyledCheckbox => UseStyledCheckbox ?? Outer?.EffectiveUseStyledCheckbox;

    /// <summary> Default for <see cref="FormOptions.IdPrefix"/> when the form doesn't set it — a
    /// root-level prefix for every control id underneath, e.g. per-MFE-instance disambiguation when the
    /// same MFE root is composed onto a page more than once. Null falls through to any enclosing
    /// <see cref="FormDefaults"/>; there is no <see cref="FormOptions"/> static default, so an unset
    /// chain simply means no form-wide prefix. </summary>
    [Parameter] public string? IdPrefix { get; set; }

    /// <summary> <see cref="IdPrefix"/> resolved through the chain of enclosing <see cref="FormDefaults"/>
    /// instances. Null only when no instance in the chain sets it. </summary>
    public string? EffectiveIdPrefix => IdPrefix ?? Outer?.EffectiveIdPrefix;

    /// <summary> Base URL prefixed onto the RCL's lazy <c>wss-*.js</c> module imports when set, so a
    /// render tree whose host page origin differs from the one serving <c>WssBlazorControls</c>'s
    /// static assets (e.g. a micro-frontend embedded into a host that doesn't serve/proxy them)
    /// resolves the import against the right origin instead of the browser default (which is
    /// <c>document.baseURI</c> — the host page). Must be absolute; a relative value would just
    /// re-resolve against the host document again. Null (default) preserves today's relative import
    /// path; null also falls through to any enclosing <see cref="FormDefaults"/>. </summary>
    [Parameter] public string? AssetBase { get; set; }

    /// <summary> <see cref="AssetBase"/> resolved through the chain of enclosing
    /// <see cref="FormDefaults"/> instances. Null only when no instance in the chain sets it. </summary>
    public string? EffectiveAssetBase => AssetBase ?? Outer?.EffectiveAssetBase;

    /// <summary> Default <see cref="UpdateTrigger"/> for controls that support it, when neither the
    /// control's own parameter nor an enclosing <see cref="FormDefaults"/> sets one — another setting
    /// with no <see cref="FormOptions"/> counterpart (like <see cref="AssetBase"/>), so the final
    /// fallback is each control's own built-in default rather than a <see cref="FormOptions"/> static.
    /// Null falls through to any enclosing <see cref="FormDefaults"/>, then to that per-control default. </summary>
    [Parameter] public UpdateTrigger? UpdateOn { get; set; }

    /// <summary> <see cref="UpdateOn"/> resolved through the chain of enclosing
    /// <see cref="FormDefaults"/> instances. Null only when no instance in the chain sets it. </summary>
    public UpdateTrigger? EffectiveUpdateOn => UpdateOn ?? Outer?.EffectiveUpdateOn;

    /// <summary> Default for <see cref="FormOptions.WarnOnDuplicateIds"/> when the form doesn't set it.
    /// Null falls through to any enclosing <see cref="FormDefaults"/>, then to true. </summary>
    [Parameter] public bool? WarnOnDuplicateIds { get; set; }

    /// <summary> <see cref="WarnOnDuplicateIds"/> resolved through the chain of enclosing
    /// <see cref="FormDefaults"/> instances. Null only when no instance in the chain sets it. </summary>
    public bool? EffectiveWarnOnDuplicateIds => WarnOnDuplicateIds ?? Outer?.EffectiveWarnOnDuplicateIds;

    /// <summary>
    /// When true, the first form field rendered beneath this component takes keyboard focus once,
    /// after this component's first render — the form-level counterpart to a single control's
    /// <c>FocusOnFirstRender</c>, and the reason it lives here rather than on a control: "first" then
    /// follows the markup instead of being pinned to whichever control happens to be written first,
    /// so reordering fields can't silently move the focus. Default (null/false) is OFF — nothing is
    /// ever focused unless a scope asks for it. Null falls through to any enclosing
    /// <see cref="FormDefaults"/>; there is no <see cref="FormOptions"/> counterpart and no static,
    /// so an unset chain simply means off.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Resolution of "first" is document order, decided in the browser</b> from the DOM between
    /// the two <c>&lt;template&gt;</c> markers this component renders while the feature is on (see
    /// <see cref="JsInteropEc.FocusFirstField"/>). Fields that can't or shouldn't take focus are
    /// skipped: disabled (<c>aria-disabled="true"</c> included — a disabled <see cref="EditBool"/>
    /// with <c>AllowFocusWhenDisabled</c> on renders no <c>disabled</c> attribute), <c>readonly</c>
    /// (unless the widget declares <c>aria-readonly="false"</c>, as a non-searchable
    /// <c>EditSelectSearch</c>/<c>EditMultiSelect</c> does — that <c>readonly</c> only blocks typing,
    /// and the control is fully operable), <c>tabindex="-1"</c>, anything inside an <c>inert</c> or
    /// <c>aria-hidden</c> subtree, and anything not actually rendered/visible (a
    /// <see cref="HidingMode"/>-hidden control, a collapsed panel). Buttons and links are not fields
    /// and are never targets.
    /// </para>
    /// <para>
    /// <b>An explicit <c>FocusOnFirstRender="true"</c> on a specific control wins.</b> The JS side
    /// declines to move focus when a field already holds it, so whichever of the two runs first, the
    /// named control ends up focused — the same deference <c>wss-overlay.js</c> already shows an
    /// in-dialog focus request. That guard also stops a second armed scope on the page from stealing
    /// focus from the first, and stops any scope from stealing it from the user.
    /// </para>
    /// <para>
    /// <b>Once per instance, on first render</b> — not on re-render, and not again when a value or
    /// the validation state changes. Each <see cref="FormDefaults"/> whose resolved value is true
    /// arms its own scope, which is what makes the dialog case work: a <see cref="FormDefaults"/>
    /// inside a <c>Modal</c>/<c>Drawer</c> first renders when the dialog opens, so that is when it
    /// focuses. An enclosing scope that already fired at page load is not re-triggered by the open.
    /// </para>
    /// <para>
    /// <b>An empty scope keeps looking, briefly.</b> When the scope contains no focusable field at
    /// all on first render — the asynchronous form: the model loads in <c>OnInitializedAsync</c> and
    /// the fields render behind an <c>@if</c> — the attempt is repeated on this component's next
    /// render batches, up to <see cref="MaxFocusAttempts"/> in total, and stops permanently at the
    /// first attempt that finds a candidate. A form that is present from the start is therefore
    /// unaffected (it settles on attempt one), and a user who has already started typing is never
    /// interrupted (a focused field counts as settled). For a strictly single attempt, put the
    /// <see cref="FormDefaults"/> inside the <c>@if</c> so its own first render is the form's.
    /// </para>
    /// <para>
    /// <b>Accessibility.</b> Moving focus on open is helpful in a focused dialog or a search-first
    /// page and harmful on a long page where the form isn't the main content: it can drop a screen
    /// reader user past the heading and context they were about to hear, and on a touch device it
    /// pops the soft keyboard over the content. That is exactly why this is opt-in per scope rather
    /// than a library-wide default — put it on the dialog or the form, not reflexively on the app root.
    /// </para>
    /// </remarks>
    [Parameter] public bool? FocusFirstField { get; set; }

    /// <summary> <see cref="FocusFirstField"/> resolved through the chain of enclosing
    /// <see cref="FormDefaults"/> instances. Null only when no instance in the chain sets it. </summary>
    public bool? EffectiveFocusFirstField => FocusFirstField ?? Outer?.EffectiveFocusFirstField;

    /// <summary> Suffix appended to <see cref="_focusScopeId"/> for the scope's closing marker; the JS
    /// side rebuilds the same name, so only one id crosses the interop boundary. </summary>
    internal const string FocusScopeEndSuffix = "-end";

    // Non-null only while this instance's scope is armed, and it is ALSO the armed flag: the markers
    // render on it and OnAfterRenderAsync fires on it, so the DOM anchor and the interop call can
    // never disagree about whether the feature is on. Decided once in OnInitialized rather than per
    // render because FormDefaults is set-once root configuration (its own cascade is IsFixed) and
    // because the markers must not appear/disappear under the diff on an unrelated parameter change.
    string? _focusScopeId;

    /// <summary>
    /// How many render batches an armed scope will look for a field in before giving up for good.
    /// The first render is one of them.
    /// </summary>
    /// <remarks>
    /// A cap, not a schedule: the retry exists for a scope that mounted BEFORE its fields did, and
    /// it stops for good the moment any attempt finds a candidate (see
    /// <see cref="OnAfterRenderAsync"/>). Ten is roughly an order of magnitude above the one-to-three
    /// extra render batches the ordinary "spinner, then the form" shape produces, so it clears that
    /// case comfortably; it is also low enough that a scope which never contains a field costs at
    /// most ten <c>querySelectorAll</c> round-trips for its entire lifetime instead of one per render
    /// forever, and low enough to bound how LATE a first field can arrive and still pull focus — a
    /// form that only appears twenty renders in is a user-driven event, not a page load, and must not
    /// move focus.
    /// </remarks>
    internal const int MaxFocusAttempts = 10;

    // Counts down from MaxFocusAttempts while armed; zero means "done, never call again" -- set
    // either by exhausting the attempts or by an attempt reporting the scope settled.
    int _focusAttemptsLeft;

    // A Guid, not a counter: several FormDefaults can be armed on one page (an MFE root plus a dialog's
    // own), and the marker ids have to be unique document-wide with no shared mutable state to
    // coordinate through -- a static counter is exactly the process-wide state this component exists
    // to avoid (one Blazor Server process serves every circuit).
    protected override void OnInitialized()
    {
        if (EffectiveFocusFirstField == true)
        {
            _focusScopeId = $"wss-focus-scope-{Guid.NewGuid():N}";
            _focusAttemptsLeft = MaxFocusAttempts;
        }
    }

    /// <summary>
    /// Fires <see cref="FocusFirstField"/> after this component's first render — by which point the
    /// whole render batch (this component's children included) has been applied to the DOM, so the
    /// query the JS side runs sees the finished form — and re-attempts on later render batches only
    /// while the scope has produced nothing to focus at all.
    /// </summary>
    /// <remarks>
    /// The retry is what makes the common asynchronous form work: a scope that mounts immediately
    /// while its fields arrive with the model (loaded in <c>OnInitializedAsync</c>, rendered behind an
    /// <c>@if</c>) has an EMPTY scope on first render, and a single first-render attempt therefore
    /// focused nothing, ever. Each attempt asks the DOM instead of guessing, and the first one that
    /// finds any candidate settles the scope permanently — so a form that was there from the start
    /// still fires exactly once, on first render, and nothing re-focuses on a later value or
    /// validation change. "A field already has focus" also counts as settled, which is what keeps a
    /// late arrival from yanking focus away from a user who has started typing. At most
    /// <see cref="MaxFocusAttempts"/> attempts are ever made. For a deterministic single attempt,
    /// put the <see cref="FormDefaults"/> INSIDE the <c>@if</c> that renders the form, so its first
    /// render is the form's.
    /// </remarks>
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_focusScopeId is null || _focusAttemptsLeft == 0) return;
        if (JsRuntime is not { } js) return;

        // Decremented BEFORE the await: OnAfterRenderAsync is not serialized against later render
        // batches, so overlapping attempts must still consume the budget.
        _focusAttemptsLeft--;
        if (await JsInteropEc.FocusFirstField(js, _focusScopeId, this))
            _focusAttemptsLeft = 0;
    }

    // The container itself, not IJSRuntime: [Inject] resolves during SetParametersAsync -- long
    // before anything asks whether the (default-OFF) FocusFirstField feature is even on -- and it
    // THROWS when the service is missing, so injecting IJSRuntime directly made merely having a
    // <FormDefaults> anywhere in a tree a hard IJSRuntime requirement. True enough of Blazor HOSTS,
    // false of renderers: Microsoft.AspNetCore.Components.Web.HtmlRenderer over a minimal service
    // provider (email templates, PDF pipelines, static HTML export) registers no IJSRuntime, and the
    // whole tree threw InvalidOperationException there. IServiceProvider is always resolvable (the
    // container registers itself), so this keeps the DI contract identical to what it was before the
    // feature existed. See FormDefaultsHtmlRendererTests.
    [Inject] IServiceProvider Services { get; set; } = default!;

    // Optional, resolved at call time: no JS runtime simply means no focus move, the same graceful
    // degradation the rest of the interop already has (see JsInteropEc's best-effort contract).
    IJSRuntime? JsRuntime => Services.GetService(typeof(IJSRuntime)) as IJSRuntime;

    [Parameter] public RenderFragment? ChildContent { get; set; }
}
