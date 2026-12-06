using System.Collections.Generic;
using System.IO;
using System.Linq;
using Blackbox.Editor.ToolBar.Utils;
using UnityEditor;
using UnityEditor.Toolbars;
using UnityEngine;

namespace Blackbox.Editor.ToolBar.ToolbarElements {
    internal sealed class ToolbarGitStatus : BaseToolbarElement {
        private bool _statusLoaded;
        private bool _isGitReady = true;
        private string _rootRepoPath;
        private List<string> _subRepoPaths = new();
        private string _buttonText = " Git";
        private string _buttonTooltip = "View and switch Git branches. A '*' indicates uncommitted changes.";
        private Texture2D _buttonIcon;

        protected override string Name => "Git Status";
        protected override string Tooltip => "View and switch Git branches. A '*' indicates uncommitted changes.";

        // No OnInit: nothing runs on domain reload. The scan happens when the menu is opened.

        public override IEnumerable<MainToolbarElement> GetDescriptors() {
            _buttonIcon ??= EditorGUIUtility.IconContent("d_CacheServerConnected").image as Texture2D;
            yield return new MainToolbarDropdown(
                new MainToolbarContent(_buttonText, _buttonIcon, _buttonTooltip),
                rect => BuildGitMenu().DropDown(rect)) { enabled = _isGitReady };
        }

        private void ScanRepositories() {
            _statusLoaded = true;
            _isGitReady = GitUtils.IsGitInstalled;

            if (!_isGitReady) {
                _buttonText = "Git: N/A";
                _buttonIcon = EditorGUIUtility.IconContent("console.warnicon.sml").image as Texture2D;
                _buttonTooltip = "Git command not found. Is Git installed and in your system's PATH?";
                RequestRefresh();
                return;
            }

            var allRepos = GitUtils.FindGitRepositories();
            var projectRoot = Directory.GetParent(Application.dataPath)!.FullName;

            _rootRepoPath = allRepos.Find(p => p == projectRoot);
            _subRepoPaths = allRepos.Where(p => p != projectRoot).ToList();

            int totalRepos = _subRepoPaths.Count + (!string.IsNullOrEmpty(_rootRepoPath) ? 1 : 0);

            if (totalRepos > 0) {
                _buttonText = $" Git: {totalRepos}";
                _buttonIcon = EditorGUIUtility.IconContent("d_CacheServerConnected").image as Texture2D;
                _buttonTooltip = $"{totalRepos} Git repositories found.";
            }
            else {
                _buttonText = "Git: (None)";
                _buttonIcon = EditorGUIUtility.IconContent("d_CacheServerDisconnected").image as Texture2D;
                _buttonTooltip = "No Git repository found in the project.";
            }

            RequestRefresh();
        }

        private GenericMenu BuildGitMenu() {
            var menu = new GenericMenu();

            if (!_statusLoaded) ScanRepositories();

            if (!_isGitReady) {
                menu.AddDisabledItem(new GUIContent("Git not found on this system"));
                return menu;
            }

            if (!string.IsNullOrEmpty(_rootRepoPath)) {
                var currentBranch = GitUtils.GetCurrentBranch(_rootRepoPath);
                var allBranches = GitUtils.GetLocalBranches(_rootRepoPath);
                var isDirty = GitUtils.HasUncommittedChanges(_rootRepoPath);
                var rootMenuName = $"Unity{(isDirty ? "*" : "")}";

                foreach (var branch in allBranches)
                    menu.AddItem(new GUIContent($"{rootMenuName}/{branch}"), branch == currentBranch,
                        () => GitUtils.SwitchBranch(_rootRepoPath, branch));
            }

            if (_subRepoPaths.Any()) {
                if (!string.IsNullOrEmpty(_rootRepoPath)) menu.AddSeparator("");

                foreach (var repoPath in _subRepoPaths) {
                    var repoName = Path.GetFileName(repoPath);
                    var currentBranch = GitUtils.GetCurrentBranch(repoPath);
                    var allBranches = GitUtils.GetLocalBranches(repoPath);
                    var isDirty = GitUtils.HasUncommittedChanges(repoPath);

                    if (!allBranches.Any()) continue;

                    var repoMenuName = $"{repoName}{(isDirty ? "*" : "")}";

                    foreach (var branch in allBranches)
                        menu.AddItem(new GUIContent($"{repoMenuName}/{branch}"), branch == currentBranch,
                            () => GitUtils.SwitchBranch(repoPath, branch));
                }
            }

            if (menu.GetItemCount() == 0)
                menu.AddDisabledItem(new GUIContent("No Git repository found"));

            menu.AddSeparator("");
            menu.AddItem(new GUIContent("Refresh"), false, ScanRepositories);

            return menu;
        }
    }
}