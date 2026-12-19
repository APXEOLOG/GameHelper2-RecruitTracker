// <copyright file="RecruitTrackerCore.Window.cs" company="None">
// Copyright (c) None. All rights reserved.
// </copyright>

namespace RecruitTracker
{
    using System.Globalization;
    using System.Numerics;
    using GameHelper.RemoteObjects.States.InGameStateObjects;
    using ImGuiNET;
    using Grid = GameOffsets.Natives.StdTuple2D<int>;

    /// <content>The list window.</content>
    public sealed partial class RecruitTrackerCore
    {
        private Grid? selected;
        private string filter = string.Empty;

        private enum Column
        {
            Star,
            Soldier,
            Power,
            Cost,
            Outposts,
            MapsAway,
        }

        private static void Cell(string text)
        {
            ImGui.TableNextColumn();
            ImGui.TextUnformatted(text);
        }

        private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

        private static (Column Column, bool Descending) SortOrder()
        {
            var specs = ImGui.TableGetSortSpecs();
            unsafe
            {
                return specs.NativePtr == null || specs.SpecsCount == 0
                    ? (Column.MapsAway, false)
                    : ((Column)specs.Specs.ColumnIndex, specs.Specs.SortDirection == ImGuiSortDirection.Descending);
            }
        }

        private void DrawWindow()
        {
            ImGui.SetNextWindowSize(new Vector2(600, 420), ImGuiCond.FirstUseEver);
            if (!ImGui.Begin(this.PluginText.Title("window.title", "Recruitment outposts", "RecruitTrackerWindow"), ref this.Settings.ShowWindow))
            {
                ImGui.End();
                return;
            }

            ImGui.SetNextItemWidth(200f);
            ImGui.InputTextWithHint("##filter", this.T("window.filter", "Soldier or tag (beast, ranged)"), ref this.filter, 64);
            ImGui.SameLine();
            ImGui.Checkbox(this.PluginText.Label("window.starred_only", "Starred only", "StarredOnly"), ref this.Settings.StarredOnly);
            ImGui.SameLine();
            ImGui.Checkbox(this.PluginText.Label("window.hide_completed", "Hide completed", "HideCompletedWindow"), ref this.Settings.HideCompleted);
            if (this.selected != null)
            {
                ImGui.SameLine();
                if (ImGui.Button(this.PluginText.Label("window.clear_route", "Clear route", "ClearRoute"))) this.selected = null;
            }

            ImGui.TextDisabled(this.StatusText());
            const ImGuiTableFlags flags = ImGuiTableFlags.RowBg | ImGuiTableFlags.BordersInnerH | ImGuiTableFlags.ScrollY | ImGuiTableFlags.Sortable;
            if (ImGui.BeginTable("##recruits", 6, flags))
            {
                ImGui.TableSetupScrollFreeze(0, 1);
                ImGui.TableSetupColumn("##star", ImGuiTableColumnFlags.WidthFixed | ImGuiTableColumnFlags.NoSort);
                ImGui.TableSetupColumn(this.T("window.soldier", "Soldier"), ImGuiTableColumnFlags.WidthStretch);
                ImGui.TableSetupColumn(this.T("window.power", "Power"), ImGuiTableColumnFlags.WidthFixed | ImGuiTableColumnFlags.PreferSortDescending);
                ImGui.TableSetupColumn(this.T("window.cost", "Cost"), ImGuiTableColumnFlags.WidthFixed);
                ImGui.TableSetupColumn(this.T("window.outposts", "Outposts"), ImGuiTableColumnFlags.WidthFixed | ImGuiTableColumnFlags.PreferSortDescending);
                ImGui.TableSetupColumn(this.T("window.maps_away", "Maps away"), ImGuiTableColumnFlags.WidthFixed | ImGuiTableColumnFlags.DefaultSort);
                ImGui.TableHeadersRow();
                foreach (var group in this.Groups()) this.DrawGroup(group);
                ImGui.EndTable();
            }

            ImGui.End();
        }

        private List<List<Outpost>> Groups()
        {
            var query = this.filter.Trim();
            var groups = this.tracker.Outposts
                .Where(o => this.Shown(o) && (!this.Settings.StarredOnly || this.IsStarred(o.Recruit)))
                .Where(o => query.Length == 0 || o.Recruit.FullName.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                            o.Recruit.Tags.Any(t => t.StartsWith(query, StringComparison.OrdinalIgnoreCase)))
                .GroupBy(o => o.Recruit.Name)
                .Select(g => g.OrderBy(o => o.MapsAway ?? int.MaxValue).ThenBy(o => o.IsCompleted)
                    .ThenBy(o => o.Grid.X).ThenBy(o => o.Grid.Y).ToList())
                .ToList();

            var (column, descending) = SortOrder();
            groups.Sort((a, b) =>
            {
                // Starred soldiers always come first.
                var star = this.IsStarred(b[0].Recruit).CompareTo(this.IsStarred(a[0].Recruit));
                if (star != 0) return star;
                var result = column switch
                {
                    Column.Power => a[0].Recruit.Power.CompareTo(b[0].Recruit.Power),
                    Column.Cost => a[0].Recruit.Cost.CompareTo(b[0].Recruit.Cost),
                    Column.Outposts => a.Count.CompareTo(b.Count),
                    Column.MapsAway => (a[0].MapsAway ?? int.MaxValue).CompareTo(b[0].MapsAway ?? int.MaxValue),
                    _ => 0,
                };
                if (result == 0) result = string.Compare(a[0].Recruit.Name, b[0].Recruit.Name, StringComparison.CurrentCultureIgnoreCase);
                return descending ? -result : result;
            });
            return groups;
        }

        private void DrawGroup(List<Outpost> group)
        {
            var recruit = group[0].Recruit;
            ImGui.PushID(recruit.Name);
            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.PushStyleColor(ImGuiCol.Text, this.IsStarred(recruit) ? this.Settings.StarColor : new Vector4(0.45f, 0.45f, 0.45f, 1f));
            if (ImGui.SmallButton("★"))
            {
                if (!this.Settings.Starred.Remove(recruit.Name)) this.Settings.Starred.Add(recruit.Name);
                this.SaveSettings();
            }

            ImGui.PopStyleColor();
            ImGui.TableNextColumn();
            var expanded = ImGui.TreeNodeEx(recruit.Name, ImGuiTreeNodeFlags.SpanAvailWidth);
            if (recruit.Tags.Count > 0 && ImGui.IsItemHovered())
            {
                ImGui.BeginTooltip();
                ImGui.TextUnformatted(string.Join(", ", recruit.Tags));
                ImGui.EndTooltip();
            }

            Cell(Number(recruit.Power));
            Cell(Number(recruit.Cost));
            Cell(Number(group.Count));
            Cell(this.Distance(group[0]));
            if (expanded)
            {
                foreach (var outpost in group) this.DrawOutpost(outpost);
                ImGui.TreePop();
            }

            ImGui.PopID();
        }

        private void DrawOutpost(Outpost o)
        {
            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.TableNextColumn();
            var isSelected = this.selected is { } grid && grid.Equals(o.Grid);
            var tier = o.Recruit.Tier == Tier.Basic ? string.Empty : $"{o.Recruit.Tier}  ";
            ImGui.BeginDisabled(!o.IsLoaded);
            if (ImGui.Selectable($"{tier}({o.Grid.X}, {o.Grid.Y})###{o.Grid.X}_{o.Grid.Y}", isSelected, ImGuiSelectableFlags.SpanAllColumns))
                this.selected = isSelected ? null : o.Grid;
            ImGui.EndDisabled();
            Cell(string.Empty);
            Cell(Number(o.Recruit.Cost));
            Cell(string.Empty);
            Cell(this.Distance(o));
        }

        private string Distance(Outpost o) => o switch
        {
            { IsCompleted: true } => this.T("window.completed", "completed"),
            { State: AtlasMapNodeState.AccessibleNow } => this.T("window.open", "open"),
            { IsLoaded: false } => this.T("window.not_loaded", "not loaded"),
            { MapsAway: { } maps } => Number(maps),
            _ => "-",
        };
    }
}
