using System;
using Godot;

namespace Isolith.UI;

/// <summary>
/// An occasional, dismissible support card, shown from the main menu only so it never interrupts a run. Not a modal.
/// Shown no sooner than two weeks after the first launch and at most once every 180 days; "don't show again" is a
/// permanent opt-out. State is kept in <c>user://support.cfg</c>. Never shown in headless runs (smoke tests, CI).
/// </summary>
public partial class SupportNotice : CanvasLayer
{
    public const string FilePath = "user://support.cfg";
    private const string Section = "support";
    public const long FirstLaunchDelayMs = 14L * 24 * 60 * 60 * 1000;
    public const long ShowIntervalMs = 180L * 24 * 60 * 60 * 1000;

    private readonly ConfigFile _file = new();
    private PanelContainer _card = null!;

    /// <summary>The pure rule: whether the card is due. <paramref name="lastShownMs"/> of -1 means never shown.</summary>
    public static bool IsDue(long firstSeenMs, long lastShownMs, bool optedOut, long nowMs)
    {
        if (optedOut) return false;
        if (nowMs - firstSeenMs < FirstLaunchDelayMs) return false;
        return lastShownMs < 0 || nowMs - lastShownMs >= ShowIntervalMs;
    }

    public override void _Ready()
    {
        if (DisplayServer.GetName() == "headless") return;
        Layer = 15;

        _file.Load(FilePath); // a missing or damaged file leaves the defaults
        long now = (long)(Time.GetUnixTimeFromSystem() * 1000.0);
        if (!_file.HasSectionKey(Section, "first_seen_ms")) _file.SetValue(Section, "first_seen_ms", now);
        long firstSeen = (long)(double)_file.GetValue(Section, "first_seen_ms", now);
        long lastShown = (long)(double)_file.GetValue(Section, "last_shown_ms", -1);
        bool optedOut = (bool)_file.GetValue(Section, "opt_out", false);

        if (IsDue(firstSeen, lastShown, optedOut, now))
        {
            _file.SetValue(Section, "last_shown_ms", now);
            Build();
        }
        Save();
    }

    private void Save() => _file.Save(FilePath);

    private void Build()
    {
        _card = new PanelContainer { Name = "SupportCard" };
        _card.AnchorLeft = 1; _card.AnchorRight = 1; _card.AnchorTop = 1; _card.AnchorBottom = 1;
        _card.OffsetLeft = -370; _card.OffsetRight = -16; _card.OffsetTop = -150; _card.OffsetBottom = -16;
        AddChild(_card);

        var column = new VBoxContainer();
        _card.AddChild(column);
        column.AddChild(new Label
        {
            Text = "Enjoying Isolith? It's free and open source. If you'd like to help keep it going, the links are in the README under Support.",
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize = new Vector2(340, 0),
        });

        var row = new HBoxContainer();
        column.AddChild(row);
        var never = new Button { Text = "Don't show again" };
        never.Pressed += () =>
        {
            _file.SetValue(Section, "opt_out", true);
            Save();
            _card.Hide();
        };
        row.AddChild(never);
        var dismiss = new Button { Text = "Dismiss" };
        dismiss.Pressed += () => _card.Hide();
        row.AddChild(dismiss);
    }
}
