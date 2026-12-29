using System.Composition;
using Microsoft.CodeAnalysis.CodeStyle;
using Microsoft.CodeAnalysis.CSharp.CodeStyle;
using Microsoft.CodeAnalysis.LanguageServer;
using Microsoft.CodeAnalysis.LanguageServer.Handler;
using Microsoft.CodeAnalysis.Options;
using Roslyn.LanguageServer.Protocol;

namespace Passenger.Roslyn.Extension;

/// <summary>Prefers <c>var</c> for locals where no .editorconfig says otherwise: Introduce Variable and the code style
/// fixes the server offers name a local's type <c>var</c> for built-in and apparent types and elsewhere alike, a global
/// option of the server's that a project's own .editorconfig still overrides.</summary>
internal sealed class VarPreferences(IGlobalOptionService options) : ILspService, IOnInitialized
{
    public Task OnInitializedAsync(ClientCapabilities clientCapabilities, RequestContext context, CancellationToken cancellationToken)
    {
        CodeStyleOption2<bool> prefer = new(true, NotificationOption2.Silent);
        options.SetGlobalOption(CSharpCodeStyleOptions.VarForBuiltInTypes, prefer);
        options.SetGlobalOption(CSharpCodeStyleOptions.VarWhenTypeIsApparent, prefer);
        options.SetGlobalOption(CSharpCodeStyleOptions.VarElsewhere, prefer);
        return Task.CompletedTask;
    }
}

[ExportCSharpVisualBasicLspServiceFactory(typeof(VarPreferences), WellKnownLspServerKinds.Any)]
[Shared]
internal sealed class VarPreferencesFactory : ILspServiceFactory
{
    private readonly IGlobalOptionService options;

    [ImportingConstructor]
    public VarPreferencesFactory(IGlobalOptionService options)
    {
        this.options = options;
    }

    public ILspService CreateILspService(LspServices lspServices, WellKnownLspServerKinds serverKind) => new VarPreferences(options);
}
