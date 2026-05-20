using System.Windows;
using EDAI.Core.Interfaces;
using EDAI.UI.ViewModels;

namespace EDAI.UI.Views;

public partial class EventConfigEditWindow : Window
{
    private readonly EventConfigEditViewModel _viewModel;
    private readonly IScriptingService _scriptingService;
    private readonly ISessionService _sessionService;
    private readonly ISettingsRepository _settingsRepo;
    private readonly ICodeSnippetRepository _codeSnippetRepo;

    public EventConfigEditWindow(EventConfigEditViewModel viewModel, IScriptingService scriptingService, ISessionService sessionService, ISettingsRepository settingsRepo, ICodeSnippetRepository codeSnippetRepo)
    {
        _viewModel        = viewModel;
        _scriptingService = scriptingService;
        _sessionService   = sessionService;
        _settingsRepo     = settingsRepo;
        _codeSnippetRepo  = codeSnippetRepo;
        DataContext       = viewModel;
        InitializeComponent();
        _viewModel.CloseRequested += (_, _) => Close();

        viewModel.OpenScriptDesigner = (isProcessScript, existingScript, testTriggerJson) =>
        {
            var designerVm = new ScriptDesignerViewModel(_scriptingService, _sessionService);
            var snippetsVm = new CodeSnippetsViewModel(_codeSnippetRepo);
            designerVm.Setup(isProcessScript, existingScript, testTriggerJson);
            var window = new ScriptDesignerWindow(designerVm, snippetsVm, _settingsRepo) { Owner = this };
            if (window.ShowDialog() == true)
                return (window.ResultScript, window.ResultTestJson);
            return null;
        };
    }

    public async Task LoadAsync(int? configId = null)
    {
        await _viewModel.LoadAsync(configId);
    }
}
