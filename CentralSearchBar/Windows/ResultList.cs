using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using CentralSearchBar.Core;
using CentralSearchBar.Game;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;

namespace CentralSearchBar.Windows;

/// <summary>The result panel: each item found with its total and its places, and the notes under them.</summary>
internal sealed class ResultList(
    SearchSession session, PendingOpen pendingOpen, RetainerNames retainerNames, ItemIcons icons, Look look)
{
    // Sizes at scale 1.
    private const float IconGap = 9;
    private const float RowPadding = 2;
    private const float LineGap = 2;
    private const float LabelGap = 4;
    private const float LocationGap = 12;
    private const float LinkPadding = 5;
    private const float RuleMarginTop = 7;
    private const float RuleMarginBottom = 3;
    private const float ScrollbarSize = 6;

    /// <summary>The height of a panel with one row, at scale 1.</summary>
    public const float MinHeight = Look.IconCell + 2 * RowPadding + 2 * Look.PanelPaddingY;

    private const float MarkShare = 0.85f;
    private const FontAwesomeIcon RecordMark = FontAwesomeIcon.Clock;
    private const string NothingFound = "沒有持有符合的道具";

    private readonly Dictionary<string, float> textWidths = [];
    private IReadOnlyList<ItemHit>? laidOut;
    private float laidOutFontSize;
    private Row[] rows = [];
    private RowStack stack = new([]);
    private bool showsRecords;
    private ItemMatches? scrolled;

    /// <summary>Whether the pointer was over the panel when it was last drawn.</summary>
    public bool IsHovered { get; private set; }

    private static float Scale => ImGuiHelpers.GlobalScale;

    private static float SmallText => Look.SmallText;

    private static Vector2 Padding => new Vector2(Look.PanelPaddingX, Look.PanelPaddingY) * Scale;

    /// <summary>The room the record mark takes before a name.</summary>
    private static float MarkWidth => Look.GlyphWidth(RecordMark, SmallText * MarkShare) + LabelGap * Scale;

    /// <summary>The panel's height, or zero when there is nothing to show.</summary>
    public float Height(float width, float maxHeight)
    {
        var innerWidth = width - 2 * Padding.X;
        LayOut(innerWidth);

        var list = session.Matches is null ? 0 : rows.Length == 0 ? SmallText : stack.Height;
        var content = list + FooterHeight(innerWidth);
        return content == 0 ? 0 : Math.Min(maxHeight, content + 2 * Padding.Y);
    }

    /// <summary>Draws the panel in a window of its own. <see cref="Height"/> must have been asked for the same width this frame.</summary>
    public void Draw(Frame frame)
    {
        IsHovered = false;
        if (frame.Size.Y == 0) return;

        if (PanelWindow.Begin("###CentralSearchBarList", frame, ImGuiWindowFlags.NoFocusOnAppearing))
        {
            IsHovered = PanelWindow.IsHovered;
            var origin = ImGui.GetWindowPos();
            look.DrawPanel(origin, origin + frame.Size);

            var inner = origin + Padding;
            var innerSize = frame.Size - 2 * Padding;
            var listHeight = Math.Max(innerSize.Y - FooterHeight(innerSize.X), 0);
            if (session.Matches is { } matches)
            {
                if (rows.Length == 0) Look.Text(NothingFound, inner, SmallText, Look.Note);
                else if (listHeight > 0) DrawList(matches, inner, innerSize.X, listHeight);
            }

            DrawFooter(inner + new Vector2(0, listHeight), innerSize.X);
        }

        ImGui.End();
    }

    private void LayOut(float width)
    {
        var fontSize = ImGui.GetFontSize();
        if (ReferenceEquals(laidOut, session.Results) && laidOutFontSize == fontSize) return;

        if (laidOutFontSize != fontSize) textWidths.Clear();
        laidOut = session.Results;
        laidOutFontSize = fontSize;

        var markWidth = MarkWidth;
        rows = [.. session.Results.Select(hit => LayOut(hit, width, markWidth))];
        stack = new([.. rows.Select(row => row.Height)]);
        showsRecords = rows.Any(row => row.Places.Any(place => place.MarkWidth > 0));
    }

    private Row LayOut(ItemHit hit, float width, float markWidth)
    {
        var textWidth = width - (Look.IconCell + IconGap) * Scale;
        var total = $"{hit.Total:N0}";
        var nameWidth = textWidth - TextWidth(total) - LocationGap * Scale;
        var nameHeight = TextWidth(hit.Name) <= nameWidth
                             ? ImGui.GetFontSize()
                             : ImGui.CalcTextSize(hit.Name, false, nameWidth).Y;

        var recorded = session.Snapshot?.Origin == SnapshotOrigin.AllaganTools;
        Place[] places =
        [
            .. hit.Locations.Select(line => new Place(
                LocationText.Describe(line.Location, retainerNames.Find, recorded),
                $"×{line.Quantity:N0}",
                recorded && line.Location.IsRetainer ? markWidth : 0,
                PlaceWindows.Of(line.Location))),
        ];
        var spots = LocationRun.Place(
            [.. places.Select(place => (place.MarkWidth + SmallTextWidth(place.Name), SmallTextWidth(place.Amount)))],
            LabelGap * Scale, LocationGap * Scale, textWidth);

        var placeLines = spots[^1].Amount.Line + 1;
        var textHeight = nameHeight + placeLines * (SmallText + LineGap * Scale);
        var height = Math.Max(Look.IconCell * Scale, textHeight) + 2 * RowPadding * Scale;
        return new(hit, total, nameWidth, nameHeight, places, spots, textHeight, height);
    }

    private void DrawList(ItemMatches matches, Vector2 origin, float width, float height)
    {
        // The scrollbar sits in the panel's right padding, so its appearing does not narrow the rows.
        using var style = ImRaii.PushStyle(ImGuiStyleVar.ScrollbarSize, ScrollbarSize * Scale);
        using var colour = ImRaii.PushColor(ImGuiCol.ChildBg, 0u).Push(ImGuiCol.ScrollbarBg, 0u);
        ImGui.SetCursorScreenPos(origin);
        using var list = ImRaii.Child("results", new Vector2(width + (ScrollbarSize + 2) * Scale, height));
        if (!list) return;

        if (scrolled != matches) ImGui.SetScrollY(0);
        scrolled = matches;

        var top = ImGui.GetCursorScreenPos();
        var (start, end) = stack.InView(ImGui.GetScrollY(), height);
        for (var i = start; i < end; i++)
        {
            using var id = ImRaii.PushId(i);
            DrawRow(rows[i], top + new Vector2(0, stack.TopOf(i)), width);
        }

        ImGui.SetCursorScreenPos(top);
        ImGui.Dummy(new Vector2(width, stack.Height));
    }

    private void DrawRow(Row row, Vector2 origin, float width)
    {
        var cell = Look.IconCell * Scale;
        look.DrawIcon(icons.Of(row.Hit.ItemId), origin + new Vector2(0, (row.Height - cell) / 2));

        var name = origin + new Vector2(cell + IconGap * Scale, (row.Height - row.TextHeight) / 2);
        Look.Text(row.Hit.Name, name, ImGui.GetFontSize(), Look.Name, row.NameWidth);
        Look.Text(row.Total, new(origin.X + width - TextWidth(row.Total), name.Y), ImGui.GetFontSize(), Look.Name);

        var firstLine = name + new Vector2(0, row.NameHeight + LineGap * Scale);
        for (var i = 0; i < row.Places.Length; i++)
        {
            var place = row.Places[i];
            var label = PositionOf(row.Spots[i].Label);
            var amount = PositionOf(row.Spots[i].Amount);
            var isHovered = place.Opens is { } target && DrawLink(i, place, target, label, amount);

            if (place.MarkWidth > 0) DrawMark(label, Look.Place);
            Look.Text(place.Name, label + new Vector2(place.MarkWidth, 0), SmallText, isHovered ? Look.White : Look.Place);
            Look.Text(place.Amount, amount, SmallText, Look.White);
        }

        Vector2 PositionOf(RunSpot spot) => firstLine + new Vector2(spot.X, spot.Line * (SmallText + LineGap * Scale));
    }

    /// <summary>Makes the place clickable and draws what shows that it is. True while the pointer is on it.</summary>
    private bool DrawLink(int index, Place place, OpenTarget target, Vector2 label, Vector2 amount)
    {
        var labelEnd = label + new Vector2(SmallTextWidth(place.Name), SmallText);
        var amountEnd = amount + new Vector2(SmallTextWidth(place.Amount), SmallText);
        var isOnOneLine = label.Y == amount.Y;

        var isHovered = DrawLinkArea($"{index}", label, isOnOneLine ? amountEnd : labelEnd);
        if (!isOnOneLine) isHovered |= DrawLinkArea($"{index} amount", amount, amountEnd);

        var underline = labelEnd + new Vector2(0, Scale);
        ImGui.GetWindowDrawList().AddLine(underline with { X = label.X }, underline, Look.LinkUnderline, Scale);
        return isHovered;

        bool DrawLinkArea(string id, Vector2 min, Vector2 max)
        {
            var padding = new Vector2(LinkPadding, LineGap) * Scale;
            ImGui.SetCursorScreenPos(min - padding);
            if (ImGui.InvisibleButton(id, max - min + 2 * padding)) pendingOpen.Request(target);
            if (!ImGui.IsItemHovered()) return false;

            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
            ImGui.GetWindowDrawList().AddRectFilled(min - padding, max + padding, Look.LinkHover, SmallText / 2);
            return true;
        }
    }

    private static void DrawMark(Vector2 position, uint colour) =>
        Look.Glyph(RecordMark, position + new Vector2(0, SmallText * (1 - MarkShare) / 2), SmallText * MarkShare, colour);

    private float FooterHeight(float width)
    {
        var notes = Notes().Sum(note => NoteHeight(note, width) + LineGap * Scale);
        return notes == 0 ? 0 : notes + RuleRoom();
    }

    private void DrawFooter(Vector2 origin, float width)
    {
        var notes = Notes().ToArray();
        if (notes.Length > 0 && session.Matches is not null) look.DrawRule(origin + new Vector2(0, RuleMarginTop * Scale), width);

        var y = origin.Y + RuleRoom();
        foreach (var note in notes)
        {
            var position = new Vector2(origin.X, y);
            if (note.HasMark) DrawMark(position, Look.Note);
            Look.Text(note.Text, position + new Vector2(NoteIndent(note), 0), SmallText, Look.Note, width - NoteIndent(note));
            y += NoteHeight(note, width) + LineGap * Scale;
        }
    }

    private float RuleRoom() =>
        session.Matches is null ? 0 : (RuleMarginTop + Look.RuleHeight + RuleMarginBottom) * Scale;

    private static float NoteIndent(Note note) => note.HasMark ? MarkWidth : 0;

    private static float NoteHeight(Note note, float width) =>
        ImGui.CalcTextSize(note.Text, false, (width - NoteIndent(note)) / Look.SmallTextShare).Y * Look.SmallTextShare;

    private IEnumerable<Note> Notes()
    {
        const string onlyLoaded = "只列出已載入的背包、兵裝庫、裝備、水晶、鞍囊與開啟中的僱員。";

        if (showsRecords) yield return new("僱員數量是上次開啟該僱員時的紀錄", HasMark: true);

        var reason = session.Snapshot?.Origin switch
        {
            SnapshotOrigin.AllaganToolsNotLoaded => "沒有載入 Allagan Tools，\n",
            SnapshotOrigin.AllaganToolsNotInitialized => "Allagan Tools 還沒準備好，\n",
            SnapshotOrigin.AllaganToolsFailed => "讀取 Allagan Tools 失敗，\n",
            _ => null,
        };
        if (reason is not null) yield return new(reason + onlyLoaded);
        if (session.ConflictNotice is { } conflict) yield return new(conflict);
    }

    /// <summary>The text's width at the normal size. Measuring thousands of rows again every second would be felt.</summary>
    private float TextWidth(string text)
    {
        if (!textWidths.TryGetValue(text, out var width)) textWidths[text] = width = ImGui.CalcTextSize(text).X;
        return width;
    }

    private float SmallTextWidth(string text) => TextWidth(text) * Look.SmallTextShare;

    /// <param name="MarkWidth">The room for the record mark before the name, or zero when the amount is live.</param>
    /// <param name="Opens">The window a click opens, or null when the place cannot be opened.</param>
    private readonly record struct Place(string Name, string Amount, float MarkWidth, OpenTarget? Opens);

    private readonly record struct Note(string Text, bool HasMark = false);

    private sealed record Row(
        ItemHit Hit, string Total, float NameWidth, float NameHeight,
        Place[] Places, IReadOnlyList<PlacedLocation> Spots, float TextHeight, float Height);
}
