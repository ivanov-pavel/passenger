using Avalonia.Controls;
using Avalonia.Layout;
using Passenger.App.Vcs;
using Passenger.Core;
using Passenger.Editor;

namespace Passenger.App.ToolWindows;

/// <summary>Chooses the repository the VCS windows show when the open folder holds several: each choice names the
/// repository, its branch and how many files changed. One repository leaves the chooser hidden. Its menu offers
/// Update Project, Push: and Fetch: of the repository chosen.</summary>
public sealed class RepositoryChooser : ToolDropDown
{
    private readonly List<(VcsController Repository, ComboBoxItem Item)> choices = [];
    private readonly ContextMenu menu = new();
    private bool showing;

    public RepositoryChooser()
    {
        HorizontalAlignment = HorizontalAlignment.Left;
        MinWidth = 260;
        SelectionChanged += (_, _) =>
        {
            if (!showing && ChosenRepository is { } chosen)
            {
                Chosen?.Invoke(this, chosen);
            }
        };
        menu.Opening += (_, _) => menu.ItemsSource = ChosenRepository is { } repository ? MenuOf(repository) : Array.Empty<Control>();
        ContextMenu = menu;
    }

    /// <summary>A repository chosen in the list, without the choice coming from the box.</summary>
    public event EventHandler<VcsController>? Chosen;

    /// <summary>Push: of the chosen repository in its menu, which the window asks of in its Push dialog.</summary>
    public event EventHandler<VcsController>? PushRequested;

    /// <summary>The repository chosen in the box, or null where it offers none.</summary>
    public VcsController? ChosenRepository => SelectedItem is ComboBoxItem { Tag: VcsController repository } ? repository : null;

    /// <summary>Lists the folder's repositories, keeping the chosen one where it is offered, else the first.</summary>
    public void Show(IReadOnlyList<VcsController> repositories, VcsController chosen)
    {
        bool several = repositories.Count > 1;
        IsVisible = several;
        showing = true;
        try
        {
            if (!several)
            {
                choices.Clear();
                ItemsSource = null;
                return;
            }
            if (choices.Count != repositories.Count || !choices.Select(choice => choice.Repository).SequenceEqual(repositories))
            {
                choices.Clear();
                foreach (VcsController repository in repositories)
                {
                    ComboBoxItem item = new() { Tag = repository };
                    ShownWords.Set(item, ContentControl.ContentProperty, Titled(repository));
                    choices.Add((repository, item));
                }
                ItemsSource = choices.Select(choice => choice.Item).ToList();
            }
            else
            {
                foreach ((VcsController repository, ComboBoxItem item) in choices)
                {
                    ShownWords.Set(item, ContentControl.ContentProperty, Titled(repository));
                }
            }
            VcsController selected = repositories.Contains(chosen) ? chosen : repositories[0];
            ComboBoxItem target = choices.First(choice => choice.Repository == selected).Item;
            if (!ReferenceEquals(SelectedItem, target))
            {
                SelectedItem = target;
            }
        }
        finally
        {
            showing = false;
        }
        RefreshChosen();
    }

    /// <summary>Chooses the repository a window was bound to, without raising <see cref="Chosen"/>.</summary>
    public void Choose(VcsController repository)
    {
        foreach ((VcsController each, ComboBoxItem item) in choices)
        {
            if (each != repository)
            {
                continue;
            }
            if (!ReferenceEquals(SelectedItem, item))
            {
                showing = true;
                try
                {
                    SelectedItem = item;
                }
                finally
                {
                    showing = false;
                }
                RefreshChosen();
            }
            return;
        }
    }

    /// <summary>A repository's words: its name, its branch, and how many files changed.</summary>
    public static Words Titled(VcsController repository)
    {
        Words name = repository.Repository is { } tree ? Words.Verbatim(VcsController.NameOf(tree)) : ToolWindowWords.NoRepositoryName;
        Words branch = repository.Branch is { } checkedOut ? Words.Verbatim(checkedOut) : ToolWindowWords.Detached;
        return repository.Changes.Count > 0 ? ToolWindowWords.RepositoryTabCounted(name, branch, repository.Changes.Count) : ToolWindowWords.RepositoryTab(name, branch);
    }

    /// <summary>The chosen repository's menu: its own Update Project, Push and Fetch.</summary>
    private Control[] MenuOf(VcsController repository) =>
    [
        ListMenus.Item(ActionTitles.UpdateProject, () => IdeErrors.Observe(repository.UpdateAsync()), repository.WhyNotRemote),
        ListMenus.Item(ActionTitles.Push, () => PushRequested?.Invoke(this, repository), repository.WhyNotRemote),
        ListMenus.Item(ActionTitles.Fetch, () => IdeErrors.Observe(repository.FetchAsync()), repository.WhyNotRemote),
    ];
}
