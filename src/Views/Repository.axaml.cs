using System;
using System.Collections.Specialized;
using System.Linq;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;

namespace SourceGit.Views
{
    public sealed record RepositorySidebarEntry(ViewModels.RepositoryNode Node, ViewModels.Repository OpenRepository)
    {
        public bool IsOpen => OpenRepository != null;
    }

    public partial class Repository : UserControl
    {
        public static readonly DirectProperty<Repository, bool> IsCommitSearchPanelVisibleProperty =
            AvaloniaProperty.RegisterDirect<Repository, bool>(
                nameof(IsCommitSearchPanelVisible),
                static o => o.IsCommitSearchPanelVisible,
                static (o, v) => o.IsCommitSearchPanelVisible = v);

        public bool IsCommitSearchPanelVisible
        {
            get => _isCommitSearchPanelVisible;
            set
            {
                if (SetAndRaise(IsCommitSearchPanelVisibleProperty, ref _isCommitSearchPanelVisible, value))
                    CalculateSidebarWidth();
            }
        }

        public static readonly DirectProperty<Repository, bool> IsNormalSidebarVisibleProperty =
            AvaloniaProperty.RegisterDirect<Repository, bool>(
                nameof(IsNormalSidebarVisible),
                static o => o.IsNormalSidebarVisible,
                static (o, v) => o.IsNormalSidebarVisible = v);

        public bool IsNormalSidebarVisible
        {
            get => _isNormalSidebarVisible;
            set
            {
                if (SetAndRaise(IsNormalSidebarVisibleProperty, ref _isNormalSidebarVisible, value))
                {
                    CalculateSidebarWidth();
                    if (value)
                        UpdateLeftSidebarLayout();
                }
            }
        }

        public static readonly DirectProperty<Repository, bool> IsRepositorySidebarVisibleProperty =
            AvaloniaProperty.RegisterDirect<Repository, bool>(
                nameof(IsRepositorySidebarVisible),
                static o => o.IsRepositorySidebarVisible,
                static (o, v) => o.IsRepositorySidebarVisible = v);

        public bool IsRepositorySidebarVisible
        {
            get => _isRepositorySidebarVisible;
            set
            {
                if (SetAndRaise(IsRepositorySidebarVisibleProperty, ref _isRepositorySidebarVisible, value))
                {
                    CalculateSidebarWidth();
                    if (value && IsLoaded)
                    {
                        RefreshRepositoryList();
                        RepositorySearchBox.Focus();
                    }
                }
            }
        }

        public static readonly DirectProperty<Repository, bool> IsRepositorySplitterVisibleProperty =
            AvaloniaProperty.RegisterDirect<Repository, bool>(
                nameof(IsRepositorySplitterVisible),
                static o => o.IsRepositorySplitterVisible,
                static (o, v) => o.IsRepositorySplitterVisible = v);

        public bool IsRepositorySplitterVisible
        {
            get => _isRepositorySplitterVisible;
            set => SetAndRaise(IsRepositorySplitterVisibleProperty, ref _isRepositorySplitterVisible, value);
        }

        public static readonly DirectProperty<Repository, double> RepositorySidebarMinHeightProperty =
            AvaloniaProperty.RegisterDirect<Repository, double>(
                nameof(RepositorySidebarMinHeight),
                static o => o.RepositorySidebarMinHeight,
                static (o, v) => o.RepositorySidebarMinHeight = v);

        public double RepositorySidebarMinHeight
        {
            get => _repositorySidebarMinHeight;
            set => SetAndRaise(RepositorySidebarMinHeightProperty, ref _repositorySidebarMinHeight, value);
        }

        public static readonly DirectProperty<Repository, GridLength> RepositorySidebarHeightProperty =
            AvaloniaProperty.RegisterDirect<Repository, GridLength>(
                nameof(RepositorySidebarHeight),
                static o => o.RepositorySidebarHeight,
                static (o, v) => o.RepositorySidebarHeight = v);

        public GridLength RepositorySidebarHeight
        {
            get => _repositorySidebarHeight;
            set
            {
                if (SetAndRaise(RepositorySidebarHeightProperty, ref _repositorySidebarHeight, value) &&
                    _isRepositorySidebarVisible &&
                    (_isNormalSidebarVisible || _isCommitSearchPanelVisible) &&
                    value.IsAbsolute &&
                    value.Value > 0)
                {
                    ViewModels.Preferences.Instance.Layout.RepositorySwitcherHeight = value.Value;
                }
            }
        }

        public static readonly DirectProperty<Repository, double> LowerSidebarMinHeightProperty =
            AvaloniaProperty.RegisterDirect<Repository, double>(
                nameof(LowerSidebarMinHeight),
                static o => o.LowerSidebarMinHeight,
                static (o, v) => o.LowerSidebarMinHeight = v);

        public double LowerSidebarMinHeight
        {
            get => _lowerSidebarMinHeight;
            set => SetAndRaise(LowerSidebarMinHeightProperty, ref _lowerSidebarMinHeight, value);
        }

        public static readonly DirectProperty<Repository, GridLength> LowerSidebarHeightProperty =
            AvaloniaProperty.RegisterDirect<Repository, GridLength>(
                nameof(LowerSidebarHeight),
                static o => o.LowerSidebarHeight,
                static (o, v) => o.LowerSidebarHeight = v);

        public GridLength LowerSidebarHeight
        {
            get => _lowerSidebarHeight;
            set => SetAndRaise(LowerSidebarHeightProperty, ref _lowerSidebarHeight, value);
        }

        public static readonly DirectProperty<Repository, double> SidebarMinWidthProperty =
            AvaloniaProperty.RegisterDirect<Repository, double>(
                nameof(SidebarMinWidth),
                static o => o.SidebarMinWidth,
                static (o, v) => o.SidebarMinWidth = v);

        public double SidebarMinWidth
        {
            get => _sidebarMinWidth;
            set => SetAndRaise(SidebarMinWidthProperty, ref _sidebarMinWidth, value);
        }

        public static readonly DirectProperty<Repository, GridLength> SidebarWidthProperty =
            AvaloniaProperty.RegisterDirect<Repository, GridLength>(
                nameof(SidebarWidth),
                static o => o.SidebarWidth,
                static (o, v) => o.SidebarWidth = v);

        public GridLength SidebarWidth
        {
            get => _sidebarWidth;
            set
            {
                if (SetAndRaise(SidebarWidthProperty, ref _sidebarWidth, value))
                {
                    var layout = ViewModels.Preferences.Instance.Layout;
                    if (_isCommitSearchPanelVisible)
                        layout.RepositorySearchCommitWidth = value.Value;
                    else if (_isNormalSidebarVisible || _isRepositorySidebarVisible)
                        layout.RepositorySidebarWidth = value.Value;
                }
            }
        }

        public Repository()
        {
            _sidebarWidth = new GridLength(ViewModels.Preferences.Instance.Layout.RepositorySidebarWidth);
            InitializeComponent();
        }

        protected override void OnLoaded(RoutedEventArgs e)
        {
            base.OnLoaded(e);
            if (App.GetLauncher() is { } launcher)
                launcher.Pages.CollectionChanged += OnOpenRepositoryTabsChanged;

            if (_isRepositorySidebarVisible)
                RefreshRepositoryList();

            UpdateSidebarSplitLayout();
            UpdateLeftSidebarLayout();
        }

        protected override void OnUnloaded(RoutedEventArgs e)
        {
            if (App.GetLauncher() is { } launcher)
                launcher.Pages.CollectionChanged -= OnOpenRepositoryTabsChanged;

            base.OnUnloaded(e);
        }

        private void OnOpenRepositoryTabsChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            if (_isRepositorySidebarVisible)
                RefreshRepositoryList();
        }

        private void OnRepositorySearchChanged(object sender, TextChangedEventArgs e)
        {
            if (_isRepositorySidebarVisible)
                RefreshRepositoryList();
        }

        private void RefreshRepositoryList()
        {
            var launcher = App.GetLauncher();
            if (launcher == null)
                return;

            var nodes = ViewModels.Preferences.Instance.RepositoryNodes;
            var filter = RepositorySearchBox.Text?.Trim();
            var openTabs = launcher.Pages
                .Where(page => page.Data is ViewModels.Repository && page.Node.MatchesSearch(filter))
                .Select(page => new RepositorySidebarEntry(page.Node, (ViewModels.Repository)page.Data))
                .ToList();
            var openPaths = openTabs.Select(entry => entry.Node.Id).ToHashSet(StringComparer.Ordinal);

            var savedRepositories = ViewModels.RepositoryNode.FindRepositories(nodes, filter)
                .Where(node => !openPaths.Contains(node.Id))
                .Select(node => new RepositorySidebarEntry(node, null));

            RepositoryList.ItemsSource = openTabs.Concat(savedRepositories).ToList();
        }

        private void OnOpenSidebarRepository(object sender, RoutedEventArgs e)
        {
            if (sender is Button { DataContext: RepositorySidebarEntry entry })
            {
                App.GetLauncher().OpenRepositoryInTab(entry.Node, null);
            }
        }

        private void OnToolBarPointerPressed(object sender, PointerPressedEventArgs e)
        {
            this.FindAncestorOfType<ChromelessWindow>()?.BeginMoveWindow(sender, e);
        }

        private async void OnOpenConfigure(object sender, RoutedEventArgs e)
        {
            if (DataContext is ViewModels.Repository repo)
            {
                await this.ShowDialogAsync(new ViewModels.RepositoryConfigure(repo));
                e.Handled = true;
            }
        }

        private async void OnSkipInProgress(object sender, RoutedEventArgs e)
        {
            if (DataContext is ViewModels.Repository repo)
                await repo.SkipMergeAsync();

            e.Handled = true;
        }

        private void OnResolveInProgress(object sender, RoutedEventArgs e)
        {
            if (DataContext is ViewModels.Repository repo)
                repo.SelectedViewIndex = 1;

            e.Handled = true;
        }

        private async void OnAbortInProgress(object sender, RoutedEventArgs e)
        {
            if (DataContext is ViewModels.Repository repo)
                await repo.AbortMergeAsync();

            e.Handled = true;
        }

        private void OnToggleSidebarFilter(object _, RoutedEventArgs e)
        {
            FilterBox.Focus();
            e.Handled = true;
        }

        private void OnPinnedBranchTreeSelectionChanged(object _1, RoutedEventArgs _2)
        {
            LocalBranchTree.UnselectAll();
            RemoteBranchTree.UnselectAll();
            TagsList.UnselectAll();
        }

        private void OnLocalBranchTreeSelectionChanged(object _1, RoutedEventArgs _2)
        {
            PinnedBranchTree.UnselectAll();
            RemoteBranchTree.UnselectAll();
            TagsList.UnselectAll();
        }

        private void OnRemoteBranchTreeSelectionChanged(object _1, RoutedEventArgs _2)
        {
            PinnedBranchTree.UnselectAll();
            LocalBranchTree.UnselectAll();
            TagsList.UnselectAll();
        }

        private void OnTagsSelectionChanged(object _1, RoutedEventArgs _2)
        {
            PinnedBranchTree.UnselectAll();
            LocalBranchTree.UnselectAll();
            RemoteBranchTree.UnselectAll();
        }

        private void OnWorktreeContextRequested(object sender, ContextRequestedEventArgs e)
        {
            if (sender is Control { DataContext: ViewModels.Worktree worktree } ctrl && DataContext is ViewModels.Repository repo)
            {
                var menu = new ContextMenu();

                var switchTo = new MenuItem();
                switchTo.Header = App.Text("Worktree.Open");
                switchTo.Icon = this.CreateMenuIcon("Icons.Folder.Open");
                switchTo.Click += (_, ev) =>
                {
                    repo.OpenWorktree(worktree);
                    ev.Handled = true;
                };
                menu.Items.Add(switchTo);
                menu.Items.Add(new MenuItem() { Header = "-" });

                if (worktree.IsLocked)
                {
                    var unlock = new MenuItem();
                    unlock.Header = App.Text("Worktree.Unlock");
                    unlock.Icon = this.CreateMenuIcon("Icons.Unlock");
                    unlock.Click += async (_, ev) =>
                    {
                        await repo.UnlockWorktreeAsync(worktree);
                        ev.Handled = true;
                    };
                    menu.Items.Add(unlock);
                }
                else
                {
                    var loc = new MenuItem();
                    loc.Header = App.Text("Worktree.Lock");
                    loc.Icon = this.CreateMenuIcon("Icons.Lock");
                    loc.IsEnabled = !worktree.IsMain;
                    loc.Click += async (_, ev) =>
                    {
                        await repo.LockWorktreeAsync(worktree);
                        ev.Handled = true;
                    };
                    menu.Items.Add(loc);
                }

                var remove = new MenuItem();
                remove.Header = App.Text("Worktree.Remove");
                remove.Icon = this.CreateMenuIcon("Icons.Clear");
                remove.IsEnabled = !worktree.IsCurrent && !worktree.IsMain;
                remove.Click += (_, ev) =>
                {
                    if (repo.CanCreatePopup())
                        repo.ShowPopup(new ViewModels.RemoveWorktree(repo, worktree));
                    ev.Handled = true;
                };
                menu.Items.Add(remove);

                var copy = new MenuItem();
                copy.Header = App.Text("Worktree.CopyPath");
                copy.Icon = this.CreateMenuIcon("Icons.Copy");
                copy.Click += async (_, ev) =>
                {
                    await this.CopyTextAsync(worktree.FullPath);
                    ev.Handled = true;
                };
                menu.Items.Add(new MenuItem() { Header = "-" });
                menu.Items.Add(copy);
                menu.Open(ctrl);
            }

            e.Handled = true;
        }

        private void OnWorktreeDoubleTapped(object sender, TappedEventArgs e)
        {
            if (sender is Control { DataContext: ViewModels.Worktree worktree } && DataContext is ViewModels.Repository repo)
                repo.OpenWorktree(worktree);

            e.Handled = true;
        }

        private void OnWorktreeListPropertyChanged(object _, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property == ItemsControl.ItemsSourceProperty || e.Property == IsVisibleProperty)
                UpdateLeftSidebarLayout();
        }

        private void OnLeftSidebarRowsChanged(object _, RoutedEventArgs e)
        {
            UpdateLeftSidebarLayout();
            e.Handled = true;
        }

        private void OnLeftSidebarSizeChanged(object _, SizeChangedEventArgs e)
        {
            if (e.HeightChanged)
                UpdateLeftSidebarLayout();
        }

        private void UpdateLeftSidebarLayout()
        {
            if (!IsLoaded || _isCommitSearchPanelVisible)
                return;

            if (DataContext is not ViewModels.Repository { UIStates: { } } vm)
                return;

            var groupHeaders = 5 + (vm.HasPinnedBranches ? 1 : 0);
            var leftHeight = LeftSidebarGroups.Bounds.Height - 28.0 * groupHeaders - 4;
            if (leftHeight <= 0)
                return;

            var localBranchRows = vm.IsLocalBranchGroupExpanded ? LocalBranchTree.Rows.Count : 0;
            var remoteBranchRows = vm.IsRemoteGroupExpanded ? RemoteBranchTree.Rows.Count : 0;
            var desiredBranches = (localBranchRows + remoteBranchRows) * 24.0;
            var desiredPinned = (vm.HasPinnedBranches && vm.IsPinnedBranchGroupExpanded) ? 24.0 * PinnedBranchTree.Rows.Count : 0;
            var desiredTag = vm.IsTagGroupExpanded ? 24.0 * TagsList.Rows : 0;
            var desiredSubmodule = vm.IsSubmoduleGroupExpanded ? 24.0 * SubmoduleList.Rows : 0;
            var desiredWorktree = vm.IsWorktreeGroupExpanded ? 24.0 * vm.Worktrees.Count : 0;
            var desiredOthers = desiredPinned + desiredTag + desiredSubmodule + desiredWorktree;
            var hasOverflow = (desiredBranches + desiredOthers > leftHeight);

            if (vm.HasPinnedBranches && vm.IsPinnedBranchGroupExpanded)
            {
                var height = desiredPinned;
                if (hasOverflow)
                {
                    var test = leftHeight - desiredBranches - desiredTag - desiredSubmodule - desiredWorktree;
                    if (test < 0)
                        height = Math.Min(120, height);
                    else
                        height = Math.Min(desiredPinned, Math.Max(120, test));
                }

                leftHeight -= height;
                PinnedBranchTree.Height = height;
                hasOverflow = (desiredBranches + desiredTag + desiredSubmodule + desiredWorktree) > leftHeight;
            }
            else
            {
                PinnedBranchTree.Height = 0;
            }

            if (vm.IsWorktreeGroupExpanded)
            {
                var height = desiredWorktree;
                if (hasOverflow)
                {
                    var test = leftHeight - desiredBranches - desiredTag - desiredSubmodule;
                    if (test < 0)
                        height = Math.Min(120, height);
                    else
                        height = Math.Max(120, test);
                }

                leftHeight -= height;
                WorktreeList.Height = height;
                hasOverflow = (desiredBranches + desiredTag + desiredSubmodule) > leftHeight;
            }

            if (vm.IsSubmoduleGroupExpanded)
            {
                var height = desiredSubmodule;
                if (hasOverflow)
                {
                    var test = leftHeight - desiredBranches - desiredTag;
                    if (test < 0)
                        height = Math.Min(120, height);
                    else
                        height = Math.Max(120, test);
                }

                leftHeight -= height;
                SubmoduleList.Height = height;
                hasOverflow = (desiredBranches + desiredTag) > leftHeight;
            }

            if (vm.IsTagGroupExpanded)
            {
                var height = desiredTag;
                if (hasOverflow)
                {
                    var test = leftHeight - desiredBranches;
                    if (test < 0)
                        height = Math.Min(120, height);
                    else
                        height = Math.Max(120, test);
                }

                leftHeight -= height;
                TagsList.Height = height;
            }

            if (leftHeight > 0 && desiredBranches > leftHeight)
            {
                var local = localBranchRows * 24.0;
                var remote = remoteBranchRows * 24.0;
                var half = leftHeight / 2;
                if (vm.IsLocalBranchGroupExpanded)
                {
                    if (vm.IsRemoteGroupExpanded)
                    {
                        if (local < half)
                        {
                            LocalBranchTree.Height = local;
                            RemoteBranchTree.Height = leftHeight - local;
                        }
                        else if (remote < half)
                        {
                            RemoteBranchTree.Height = remote;
                            LocalBranchTree.Height = leftHeight - remote;
                        }
                        else
                        {
                            LocalBranchTree.Height = half;
                            RemoteBranchTree.Height = half;
                        }
                    }
                    else
                    {
                        LocalBranchTree.Height = leftHeight;
                    }
                }
                else if (vm.IsRemoteGroupExpanded)
                {
                    RemoteBranchTree.Height = leftHeight;
                }
            }
            else
            {
                if (vm.IsLocalBranchGroupExpanded)
                {
                    var height = localBranchRows * 24;
                    LocalBranchTree.Height = height;
                }

                if (vm.IsRemoteGroupExpanded)
                {
                    var height = remoteBranchRows * 24;
                    RemoteBranchTree.Height = height;
                }
            }
        }

        private void OnOpenSortLocalBranchMenu(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && DataContext is ViewModels.Repository repo)
            {
                var isSortByName = repo.IsSortingLocalBranchByName;
                var byNameAsc = new MenuItem();
                byNameAsc.Header = App.Text("Repository.BranchSort.ByName");
                if (isSortByName)
                    byNameAsc.Icon = this.CreateMenuIcon("Icons.Check");
                byNameAsc.Click += (_, ev) =>
                {
                    if (!isSortByName)
                        repo.IsSortingLocalBranchByName = true;
                    ev.Handled = true;
                };

                var byCommitterDate = new MenuItem();
                byCommitterDate.Header = App.Text("Repository.BranchSort.ByCommitterDate");
                if (!isSortByName)
                    byCommitterDate.Icon = this.CreateMenuIcon("Icons.Check");
                byCommitterDate.Click += (_, ev) =>
                {
                    if (isSortByName)
                        repo.IsSortingLocalBranchByName = false;
                    ev.Handled = true;
                };

                var menu = new ContextMenu();
                menu.Placement = PlacementMode.BottomEdgeAlignedLeft;
                menu.Items.Add(byNameAsc);
                menu.Items.Add(byCommitterDate);
                menu.Open(button);
            }

            e.Handled = true;
        }

        private void OnOpenSortRemoteBranchMenu(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && DataContext is ViewModels.Repository repo)
            {
                var isSortByName = repo.IsSortingRemoteBranchByName;
                var byNameAsc = new MenuItem();
                byNameAsc.Header = App.Text("Repository.BranchSort.ByName");
                if (isSortByName)
                    byNameAsc.Icon = this.CreateMenuIcon("Icons.Check");
                byNameAsc.Click += (_, ev) =>
                {
                    if (!isSortByName)
                        repo.IsSortingRemoteBranchByName = true;
                    ev.Handled = true;
                };

                var byCommitterDate = new MenuItem();
                byCommitterDate.Header = App.Text("Repository.BranchSort.ByCommitterDate");
                if (!isSortByName)
                    byCommitterDate.Icon = this.CreateMenuIcon("Icons.Check");
                byCommitterDate.Click += (_, ev) =>
                {
                    if (isSortByName)
                        repo.IsSortingRemoteBranchByName = false;
                    ev.Handled = true;
                };

                var menu = new ContextMenu();
                menu.Placement = PlacementMode.BottomEdgeAlignedLeft;
                menu.Items.Add(byNameAsc);
                menu.Items.Add(byCommitterDate);
                menu.Open(button);
            }

            e.Handled = true;
        }

        private void OnOpenSortTagMenu(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && DataContext is ViewModels.Repository repo)
            {
                var isSortByName = repo.IsSortingTagsByName;
                var byCreatorDate = new MenuItem();
                byCreatorDate.Header = App.Text("Repository.Tags.OrderByCreatorDate");
                if (!isSortByName)
                    byCreatorDate.Icon = this.CreateMenuIcon("Icons.Check");
                byCreatorDate.Click += (_, ev) =>
                {
                    if (isSortByName)
                        repo.IsSortingTagsByName = false;
                    ev.Handled = true;
                };

                var byName = new MenuItem();
                byName.Header = App.Text("Repository.Tags.OrderByName");
                if (isSortByName)
                    byName.Icon = this.CreateMenuIcon("Icons.Check");
                byName.Click += (_, ev) =>
                {
                    if (!isSortByName)
                        repo.IsSortingTagsByName = true;
                    ev.Handled = true;
                };

                var menu = new ContextMenu();
                menu.Placement = PlacementMode.BottomEdgeAlignedLeft;
                menu.Items.Add(byName);
                menu.Items.Add(byCreatorDate);
                menu.Open(button);
            }

            e.Handled = true;
        }

        private async void OnPruneWorktrees(object sender, RoutedEventArgs e)
        {
            if (DataContext is ViewModels.Repository repo)
                await repo.PruneWorktreesAsync();

            e.Handled = true;
        }

        private void OnRemoveSelectedHistoryFilter(object sender, RoutedEventArgs e)
        {
            if (DataContext is ViewModels.Repository repo && sender is Button { DataContext: Models.HistoryFilter filter })
                repo.RemoveHistoryFilter(filter);

            e.Handled = true;
        }

        private async void OnBisectCommand(object sender, RoutedEventArgs e)
        {
            if (sender is Button button &&
                DataContext is ViewModels.Repository { IsBisectCommandRunning: false } repo &&
                repo.CanCreatePopup())
                await repo.ExecBisectCommandAsync(button.Tag as string);

            e.Handled = true;
        }

        private void OnRightPagePropertyChanged(object sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property == Control.IsVisibleProperty && sender is Control page)
            {
                var diffViewer = page.FindDescendantOfType<DiffView>();
                diffViewer?.ToggleHotkeyBindings(page.IsVisible);
            }
        }

        private void CalculateSidebarWidth()
        {
            var layout = ViewModels.Preferences.Instance.Layout;
            if (_isCommitSearchPanelVisible)
            {
                SidebarMinWidth = 200;
                SidebarWidth = new GridLength(layout.RepositorySearchCommitWidth, GridUnitType.Pixel);
            }
            else if (_isNormalSidebarVisible || _isRepositorySidebarVisible)
            {
                SidebarMinWidth = 200;
                SidebarWidth = new GridLength(layout.RepositorySidebarWidth, GridUnitType.Pixel);
            }
            else
            {
                SidebarMinWidth = 0;
                SidebarWidth = new GridLength(0, GridUnitType.Pixel);
            }

            UpdateSidebarSplitLayout();
        }

        private void UpdateSidebarSplitLayout()
        {
            var hasLower = _isNormalSidebarVisible || _isCommitSearchPanelVisible;
            if (_isRepositorySidebarVisible && hasLower)
            {
                IsRepositorySplitterVisible = true;
                RepositorySidebarMinHeight = 100;
                LowerSidebarMinHeight = 120;
                RepositorySidebarHeight = new GridLength(
                    Math.Max(100, ViewModels.Preferences.Instance.Layout.RepositorySwitcherHeight),
                    GridUnitType.Pixel);
                LowerSidebarHeight = new GridLength(1, GridUnitType.Star);
            }
            else if (_isRepositorySidebarVisible)
            {
                IsRepositorySplitterVisible = false;
                RepositorySidebarMinHeight = 0;
                LowerSidebarMinHeight = 0;
                RepositorySidebarHeight = new GridLength(1, GridUnitType.Star);
                LowerSidebarHeight = new GridLength(0, GridUnitType.Pixel);
            }
            else if (hasLower)
            {
                IsRepositorySplitterVisible = false;
                RepositorySidebarMinHeight = 0;
                LowerSidebarMinHeight = 0;
                RepositorySidebarHeight = new GridLength(0, GridUnitType.Pixel);
                LowerSidebarHeight = new GridLength(1, GridUnitType.Star);
            }
            else
            {
                IsRepositorySplitterVisible = false;
                RepositorySidebarMinHeight = 0;
                LowerSidebarMinHeight = 0;
                RepositorySidebarHeight = new GridLength(0, GridUnitType.Pixel);
                LowerSidebarHeight = new GridLength(0, GridUnitType.Pixel);
            }
        }

        private bool _isRepositorySidebarVisible;
        private bool _isNormalSidebarVisible = true;
        private bool _isCommitSearchPanelVisible = false;
        private bool _isRepositorySplitterVisible = false;
        private double _repositorySidebarMinHeight = 0;
        private GridLength _repositorySidebarHeight = new GridLength(0, GridUnitType.Pixel);
        private double _lowerSidebarMinHeight = 0;
        private GridLength _lowerSidebarHeight = new GridLength(1, GridUnitType.Star);
        private double _sidebarMinWidth = 200;
        private GridLength _sidebarWidth;
    }
}
