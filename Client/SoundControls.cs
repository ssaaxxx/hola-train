using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;

namespace Hola.Train;

internal partial class TrainWindow
{
    private readonly ITrainAudio audio;
    private double saveVolumeAt = double.PositiveInfinity;
    private Action? refreshSoundPanel;
    private int lastPanelSong;

    private void AttachSound()
    {
        AddHandler(Button.ClickEvent, (_, e) =>
        {
            if (e.Source is Button button && button is not RepeatButton && !button.Classes.Contains("caption"))
                audio.Play(Cue.Tap);
        });
    }

    private void ToggleMute()
    {
        Profile.Muted = !Profile.Muted;
        UpdateSound();
        refreshSoundPanel?.Invoke();
        if (Save() && refreshSoundPanel == null) Notify(Profile.Muted ? "已静音    再按 M 恢复" : "已恢复声音");
    }

    private void UpdateSound()
    {
        if (!started || closed || !slot.Writable) return;
        if (session == null || away || Profile.Muted)
        {
            audio.Update(default);
            return;
        }
        double speed = 0;
        if (ShowingTrain && Game.Moving && !Active.Paused)
        {
            double ramp = Math.Min(Game.Remaining, Game.Duration - Game.Remaining);
            speed = Game.Speed * Math.Clamp(ramp / 3, 0, 1);
        }
        audio.Update(new SoundScene(ActualThemeVariant == ThemeVariant.Dark,
            Active.Paused ? 0 : Profile.MusicVolume, Profile.EffectsVolume, (int)Math.Round(speed), Profile.Song));
    }

    private int CurrentSong
    {
        get
        {
            if (Profile.Song != 0) return Profile.Song;
            return RailPlaylist.ForTheme(ActualThemeVariant == ThemeVariant.Dark, audio.CurrentSong);
        }
    }

    private string SongStatus => Active.Paused ? "运营已暂停" : Profile.Muted || Profile.MusicVolume == 0
        ? "音乐已静音" : Profile.Song == 0 ? "随主题轮播" : "单曲循环";

    private void Radio()
    {
        void SelectSong(int id)
        {
            if (Profile.Song == id) return;
            Profile.Song = id;
            UpdateSound();
            Save();
            Radio();
        }

        Button Song(int id, char city, string style)
        {
            var selected = Profile.Song == id;
            var name = RailPlaylist.Name(id);
            var label = Col(4, Text(name, 15, "Ink", true), Text(style, 13, "Muted"));
            var button = Fill(DeskButton(Side("Auto,*,Auto", 9, new Postcard(city, 66), label,
                Text(selected ? "✓" : "", 17, "Green", true)), () => SelectSong(id), name, selected ? "on" : "tile"));
            button.Padding = new(10, 10, 10, 12);
            Hint(button, selected ? "已选为单曲循环" : $"单曲循环《{name}》");
            return button;
        }

        var automatic = Profile.Song == 0;
        var auto = Fill(DeskButton(Side("Auto,*,Auto", 10, new Pixel("note", 25),
            Col(3, Text(RailPlaylist.Name(0), 15, "Ink", true), Text("晴昼和星夜各有三首，播完自动换曲", 13, "Muted")),
            Text(automatic ? "✓" : "", 18, "Green", true)), () => SelectSong(0), RailPlaylist.Name(0), automatic ? "on" : "tile"));
        auto.Padding = new(14, 9, 14, 11);
        var day = Col(7, Text("晴昼", 14, "Green", true),
            Song(RailPlaylist.Fields, 'B', "轻快摇摆"), Song(RailPlaylist.Harbor, 'D', "海岛弹拨"),
            Song(RailPlaylist.Valley, 'E', "三拍舞曲"));
        var night = Col(7, Text("星夜", 14, "Green", true),
            Song(RailPlaylist.Pines, 'A', "月下慢拍"), Song(RailPlaylist.Rain, 'G', "雨声钢琴"),
            Song(RailPlaylist.Aurora, 'L', "星光琴音"));
        var now = Text("", 14, Cream, true);
        var status = Text("", 13, Soft);
        var display = FrameBox(Side("Auto,*,Auto", 10, new Pixel("speaker", 24), now, status), "sign", 12);
        var body = Col(12, display, auto, Side("*,*", 12, day, night));
        void Back() => Settings("列车电台");
        var footer = Side("*,Auto", 6, Text("点曲名可单曲循环", 13, "Muted"), Link("返回设置", Back, "action"));
        refreshSoundPanel = () =>
        {
            now.Text = RailPlaylist.Name(CurrentSong);
            status.Text = SongStatus;
        };
        refreshSoundPanel();
        ShowDialogCard("列车电台", body, footer, icon: "note", focus: RailPlaylist.Name(Profile.Song), back: Back);
    }

    private Control SoundOptions()
    {
        var title = Text("", 13, "Muted");
        var mute = Text("", 14, "Green", true);
        var toggle = Btn(mute, ToggleMute, "print", "切换静音    M");
        toggle.Padding = new(7, 0);
        var radio = DeskButton(Row(8, Text("列车电台", 15, "Ink", true), title, Text("›", 19, "Green", true)),
            Radio, "列车电台");
        radio.HorizontalAlignment = HorizontalAlignment.Left;
        Hint(radio, "选择背景音乐或随主题轮播");
        var heading = Side("*,Auto", 6, radio, toggle);
        var levels = Col(3, Volume("音乐", "note", Profile.MusicVolume, v => Profile.MusicVolume = v),
            Volume("音效", "speaker", Profile.EffectsVolume, v => Profile.EffectsVolume = v));
        refreshSoundPanel = () =>
        {
            mute.Text = Profile.Muted ? "恢复声音    M" : "全部静音    M";
            levels.Opacity = Profile.Muted ? .68 : 1;
            title.Text = $"{SongStatus}    {RailPlaylist.Name(CurrentSong)}";
        };
        refreshSoundPanel();
        return Col(3, heading, levels);

        Control Volume(string label, string sprite, int value, Action<int> change)
        {
            var level = Text(value + "%", 14, "Green", true);
            level.TextAlignment = TextAlignment.Right;
            var slider = new Slider
            {
                Minimum = 0, Maximum = 100, Value = value, SmallChange = 5, LargeChange = 10,
                IsSnapToTickEnabled = true, TickFrequency = 5, Orientation = Orientation.Horizontal
            };
            AutomationProperties.SetName(slider, label + "音量");
            slider.ValueChanged += (_, e) =>
            {
                int current = (int)Math.Round(e.NewValue);
                level.Text = current + "%";
                change(current);
                UpdateSound();
                refreshSoundPanel?.Invoke();
                if (sprite == "speaker") audio.Play(Cue.Tap);
                // Coalesce drag updates. Closing or minimizing still flushes immediately.
                saveVolumeAt = watch.Elapsed.TotalSeconds + .45;
            };
            return Side("Auto,*,46", 12, Row(7, new Pixel(sprite, 24), Text(label, 14, "Ink", true)), slider, level);
        }
    }
}
