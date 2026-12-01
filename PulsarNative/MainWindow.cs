using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Pulsar_Pack_Creator.IO;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;

namespace Pulsar_Pack_Creator;

public partial class MainWindow : Window
{
    public class Parameters
    {
        public byte regsMode;
        public bool hasTTTrophies;
        public bool has200cc;
        public bool hasUMTs;
        public bool hasFeather;
        public bool hasMegaTC;
        public uint prob100cc = 10;
        public uint prob150cc = 65;
        public uint probMirror = 25;
        public int wiimmfiRegion = -1;
        public uint trackBlocking;
        public byte chooseNextTrackTimer = 10;
        public string modFolderName = "";
    }

    public class Cup
    {
        public const string defaultFile = "File";
        public const string defaultTrack = "Name";
        public const string defaultAuthor = "Author";
        public const string defaultVersion = "Version";
        public const int maxCupIcons = 100;

        public static readonly string[] defaultNames =
        {
            "Amp", "Baron Brr", "Barribad", "Beanie", "Blitty", "Block", "Blooper", "Bob-omb King",
            "Boo", "Boom Boom", "Brick Block", "Broggy", "Broozer", "Broque Madame", "Bullet Bill",
            "Chargin' Chuck", "Cheep Cheep", "Chomp", "Chuboomba", "Clock", "Coin", "Cortex", "Dimentio",
            "Dixie Kong", "Dolphin", "Dreambert", "Fantasma", "Fawful", "Feather", "Flipbug", "Flutter",
            "Fuzzy", "Galoomba", "Gearmo", "Geno", "Glamdozer", "Glydon", "Goob", "Goomba", "Goombette",
            "Goonie", "Grambi", "Grubba", "Hammer Bro", "Hariet", "Honeybee", "Hootz", "Kalimba",
            "Kamella", "Krool", "Lady Lima", "Lakitu", "Launch Star", "Lord Fredrik", "Lubba", "Luma",
            "Major Burrows", "Mallow", "Marilyn", "Midbus", "Morton", "Mouser", "Nabbit", "Ninji",
            "O'Chunks", "Oho Jee", "P-Wing", "Pa-Patch", "Peasley", "Penguin", "Pianta", "Pointy Tucks",
            "Pokey", "Polterpup", "Pom Pom", "Popple", "Porcupuffer", "Queen Bean", "Retrocloud",
            "Retroflower", "Rollodillo", "Shroob", "Shy Guy", "Sir Grodus", "Spike Blop",
            "Spiky Cheep Cheep", "Sprixie", "Starlow", "Stuffwell", "Sumo Bro", "Tiki Buzz",
            "Toothberry", "Tornado", "Tostarenan", "Urchin", "Wart", "Whacka", "Whomp", "X-Naut",
            "Yoshi Egg"
        };

        public class Track
        {
            public class Variant
            {
                public Variant()
                {
                    slot = 0x08;
                    musicSlot = 0x08;
                    fileName = defaultFile;
                    trackName = defaultTrack;
                    authorName = defaultAuthor;
                    versionName = defaultVersion;
                }

                public Variant(PulsarGame.Variant raw) : this()
                {
                    slot = raw.slot;
                    musicSlot = raw.musicSlot;
                }

                public string fileName = defaultFile;
                public string trackName = defaultTrack;
                public string authorName = defaultAuthor;
                public string versionName = defaultVersion;
                public byte slot = 0x08;
                public byte musicSlot = 0x08;
            }

            public Track()
            {
                main = new Variant();
                variants = new List<Variant>();
                expertFileNames = new[] { "", "", "", "" };
            }

            public string commonName = null;
            public Variant main;
            public List<Variant> variants;
            public string[] expertFileNames;
        }

        public static Func<uint> CurrentIndexProvider = () => 0;
        public uint idx;
        public Track[] tracks;
        public string iconName = "";
        public string name = "";

        public Cup(uint index)
        {
            idx = index;
            tracks = Enumerable.Range(0, 4).Select(_ => new Track()).ToArray();

            if (index < maxCupIcons)
            {
                name = defaultNames[index];
                iconName = $"{name}.png";
            }
        }

        public Cup(PulsarGame.TrackV3[] rawTracks, PulsarGame.Variant[] rawVariants)
            : this(CurrentIndexProvider())
        {
            int variantIndex = 0;
            for (int i = 0; i < 4; i++)
            {
                if (rawTracks[i].slot >= 0x20)
                    tracks[i].main.slot = 0x08;
                else
                {
                    tracks[i].main.slot = rawTracks[i].slot;
                    for (int j = 0; j < rawTracks[i].variantCount; j++)
                    {
                        if (variantIndex < rawVariants.Length)
                            tracks[i].variants.Add(new Track.Variant(rawVariants[variantIndex++]));
                    }
                }
                tracks[i].main.musicSlot = rawTracks[i].musicSlot;
            }
        }

        public Cup(PulsarGame.CupV2 raw) : this(CurrentIndexProvider())
        {
            for (int i = 0; i < 4; i++)
            {
                PulsarGame.Track source = raw.tracks[i];
                tracks[i].main.slot = source.slot >= 0x20 ? (byte)0x08 : source.slot;
                tracks[i].main.musicSlot = source.musicSlot;
            }
        }

        public Cup(PulsarGame.CupV1 raw) : this(CurrentIndexProvider())
        {
            for (int i = 0; i < 4; i++)
            {
                PulsarGame.Track source = raw.tracks[i];
                tracks[i].main.slot = source.slot >= 0x20 ? (byte)0x08 : source.slot;
                tracks[i].main.musicSlot = source.musicSlot;
            }
        }
    }

    public Parameters parameters { get; } = new();
    public List<Cup> cups { get; } = new();
    public ushort ctsCupCount = 1;
    public string date = DateTime.Today.ToString("d", CultureInfo.CurrentCulture);
    public ushort[] trophyCount = new ushort[4];
    public string[,,] regsExperts = new string[8, 4, 4];
    public ushort curCup;
    public ushort curRegsCup;

    private string workspace;
    private readonly ComboBox cupSelector = new();
    private readonly TextBlock statusText = new();
    private readonly TextBox modFolderBox = new();
    private readonly TextBox wiimmfiBox = new();
    private readonly TextBox dateBox = new();
    private readonly TextBox cupNameBox = new();
    private readonly TextBox cupIconBox = new();
    private readonly TextBox cupCountBox = new();
    private readonly CheckBox trophiesBox = new() { Content = "Time-trial trophies" };
    private readonly CheckBox cc200Box = new() { Content = "Enable 200cc" };
    private readonly CheckBox umtBox = new() { Content = "Ultra Mini-Turbos" };
    private readonly CheckBox featherBox = new() { Content = "Feather" };
    private readonly CheckBox megaTcBox = new() { Content = "Mega Thunder Cloud" };
    private readonly TextBox cc100Box = new();
    private readonly TextBox cc150Box = new();
    private readonly TextBox hawTimerBox = new();
    private readonly ComboBox trackBlockingBox = new();
    private readonly TextBox[,] ghostBoxes = new TextBox[4, 4];
    private readonly StackPanel trackRows = new();
    private readonly TextBlock selectedCupTitle = new();

    private bool refreshing;
    private readonly string[] trackBlockingNames =
    {
        "No blocking", "Block after 2 tracks", "Block after 4 tracks",
        "Block after 8 tracks", "Block after 16 tracks", "Block after 32 tracks"
    };
    private static readonly ushort[] trackBlockingValues = { 0, 2, 4, 8, 16, 32 };

    public MainWindow()
    {
        Title = "Pulsar Pack Creator";
        Width = 1320;
        Height = 880;
        MinWidth = 1050;
        MinHeight = 720;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        Cup.CurrentIndexProvider = () => (uint)cups.Count;
        cups.Add(new Cup(0));
        InitializeWorkspace();
        Content = BuildInterface();
        RefreshCup();
        ToolPaths.PrepareEnvironment();

        if (ToolPaths.Exists("wszst") && ToolPaths.Exists("wimgt"))
        {
            SetStatus("Preparing native Wiimm tools and default cup artwork…");
            _ = Task.Run(() =>
            {
                try
                {
                    IOBase.ExtractDefaultTPLs();
                    Dispatcher.UIThread.Post(() =>
                        SetStatus("Native toolchain ready. Add tracks to the input folder, then build your distribution."));
                }
                catch (Exception ex)
                {
                    Dispatcher.UIThread.Post(() =>
                        SetStatus($"Wiimm tools were found, but default cup artwork could not be extracted: {ex.Message}"));
                }
            });
        }
        else
        {
            SetStatus("Wiimm tools are missing. The app UI is available, but builds are disabled until the bundled tools are present.");
        }
    }

    private void InitializeWorkspace()
    {
        workspace = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            "Pulsar Pack Creator");

        Directory.CreateDirectory(workspace);
        Directory.CreateDirectory(Path.Combine(workspace, "input"));
        Directory.CreateDirectory(Path.Combine(workspace, "input", "CupIcons"));
        Directory.CreateDirectory(Path.Combine(workspace, "output"));
        Directory.CreateDirectory(Path.Combine(workspace, "temp"));

        foreach (string modeFolder in PulsarGame.ttModeFolders.Cast<string>())
            Directory.CreateDirectory(Path.Combine(workspace, "input", modeFolder));

        string bmgTemplate = Path.Combine(workspace, "temp", "PulsarBMG.txt");
        if (!File.Exists(bmgTemplate))
            File.WriteAllText(bmgTemplate, PulsarRes.BMG);

        Directory.SetCurrentDirectory(workspace);
    }

    private Control BuildInterface()
    {
        var root = new Grid
        {
            RowDefinitions = new RowDefinitions("Auto,*,Auto"),
            Margin = new Thickness(18),
            RowSpacing = 12
        };

        var header = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,Auto"),
            ColumnSpacing = 14
        };

        var titleStack = new StackPanel { Spacing = 2 };
        titleStack.Children.Add(new TextBlock
        {
            Text = "Pulsar Pack Creator",
            FontSize = 26,
            FontWeight = FontWeight.Bold
        });
        titleStack.Children.Add(new TextBlock
        {
            Text = "Native macOS edition · Mario Kart Wii distribution builder",
            Foreground = Brushes.Gray,
            FontSize = 13
        });
        header.Children.Add(titleStack);

        var cupNav = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, VerticalAlignment = VerticalAlignment.Center };
        cupNav.Children.Add(new Button { Content = "−", Width = 36, Height = 34, Command = new RelayCommand(RemoveCup) });
        cupCountBox.Width = 62;
        cupCountBox.Text = "1";
        cupCountBox.VerticalContentAlignment = VerticalAlignment.Center;
        cupCountBox.HorizontalContentAlignment = HorizontalAlignment.Center;
        cupCountBox.Watermark = "Cups";
        cupCountBox.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter)
                SetCupCount();
        };
        cupNav.Children.Add(cupCountBox);
        cupNav.Children.Add(new Button { Content = "+", Width = 36, Height = 34, Command = new RelayCommand(AddCup) });
        cupSelector.Width = 245;
        cupSelector.VerticalContentAlignment = VerticalAlignment.Center;
        cupSelector.SelectionChanged += (_, _) =>
        {
            if (!refreshing && cupSelector.SelectedIndex >= 0)
            {
                curCup = (ushort)cupSelector.SelectedIndex;
                RefreshCup();
            }
        };
        cupNav.Children.Add(cupSelector);
        header.Children.Add(cupNav);
        Grid.SetColumn(cupNav, 1);
        root.Children.Add(header);

        var tabs = new TabControl();
        tabs.Items.Add(new TabItem { Header = "Tracks", Content = BuildTracksPage() });
        tabs.Items.Add(new TabItem { Header = "Ghosts", Content = BuildGhostsPage() });
        tabs.Items.Add(new TabItem { Header = "Distribution settings", Content = BuildOptionsPage() });
        Grid.SetRow(tabs, 1);
        root.Children.Add(tabs);

        var footer = new Grid
        {
            RowDefinitions = new RowDefinitions("Auto,Auto"),
            ColumnDefinitions = new ColumnDefinitions("*,Auto"),
            ColumnSpacing = 12,
            RowSpacing = 8
        };
        statusText.Text = "Ready";
        statusText.Foreground = Brushes.Gray;
        statusText.TextWrapping = TextWrapping.Wrap;
        footer.Children.Add(statusText);

        var actions = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
        actions.Children.Add(new Button { Content = "Open input folder", Margin = new Thickness(4), Command = new RelayCommand(() => IOBase.OpenDir(Path.Combine(workspace, "input"))) });
        actions.Children.Add(new Button { Content = "Add .szs tracks…", Margin = new Thickness(4), Command = new AsyncRelayCommand(AddTracksAsync) });
        actions.Children.Add(new Button { Content = "Import .pul…", Margin = new Thickness(4), Command = new AsyncRelayCommand(ImportConfigAsync) });
        actions.Children.Add(new Button { Content = "Build config", Margin = new Thickness(4), Command = new AsyncRelayCommand(() => BuildAsync(Builder.BuildParams.ConfigOnly, true)) });
        actions.Children.Add(new Button { Content = "Build config + tracks", Margin = new Thickness(4), Command = new AsyncRelayCommand(() => BuildAsync(Builder.BuildParams.ConfigAndTracks, true)) });
        var fullButton = new Button { Content = "Build full pack", Margin = new Thickness(4), FontWeight = FontWeight.Bold };
        fullButton.Command = new AsyncRelayCommand(() => BuildAsync(Builder.BuildParams.Full, true));
        actions.Children.Add(fullButton);
        footer.Children.Add(actions);
        Grid.SetColumn(actions, 1);
        Grid.SetRow(actions, 0);

        var outputHint = new TextBlock
        {
            Text = $"Workspace: {workspace}",
            Foreground = Brushes.Gray,
            FontSize = 11
        };
        footer.Children.Add(outputHint);
        Grid.SetRow(outputHint, 1);
        Grid.SetColumnSpan(outputHint, 2);

        Grid.SetRow(footer, 2);
        root.Children.Add(footer);
        return root;
    }

    private Control BuildTracksPage()
    {
        var page = new Grid { RowDefinitions = new RowDefinitions("Auto,Auto,*"), RowSpacing = 12 };

        var cupHeader = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto"),
            ColumnSpacing = 10
        };
        selectedCupTitle.FontSize = 20;
        selectedCupTitle.FontWeight = FontWeight.SemiBold;
        cupHeader.Children.Add(selectedCupTitle);

        var nameRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, VerticalAlignment = VerticalAlignment.Center };
        nameRow.Children.Add(new TextBlock { Text = "Cup name", VerticalAlignment = VerticalAlignment.Center, Foreground = Brushes.Gray });
        cupNameBox.Width = 180;
        nameRow.Children.Add(cupNameBox);
        cupHeader.Children.Add(nameRow);
        Grid.SetColumn(nameRow, 1);

        var iconRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, VerticalAlignment = VerticalAlignment.Center };
        iconRow.Children.Add(new TextBlock { Text = "Icon filename", VerticalAlignment = VerticalAlignment.Center, Foreground = Brushes.Gray });
        cupIconBox.Width = 155;
        iconRow.Children.Add(cupIconBox);
        iconRow.Children.Add(new Button { Content = "Browse PNG…", Command = new AsyncRelayCommand(ChooseCupIconAsync) });
        cupHeader.Children.Add(iconRow);
        Grid.SetColumn(iconRow, 2);
        page.Children.Add(cupHeader);

        var trackHint = new TextBlock
        {
            Text = "Track files are copied into input/ as .szs files. Enter each filename without the .szs extension.",
            Foreground = Brushes.Gray,
            FontSize = 12
        };
        Grid.SetRow(trackHint, 1);
        page.Children.Add(trackHint);

        var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        trackRows.Spacing = 8;
        scroll.Content = trackRows;
        Grid.SetRow(scroll, 2);
        page.Children.Add(scroll);

        cupNameBox.TextChanged += (_, _) =>
        {
            if (!refreshing && cups.Count > curCup)
                cups[curCup].name = cupNameBox.Text ?? "";
        };
        cupIconBox.TextChanged += (_, _) =>
        {
            if (!refreshing && cups.Count > curCup)
                cups[curCup].iconName = cupIconBox.Text ?? "";
        };

        return page;
    }

    private Control BuildGhostsPage()
    {
        var grid = new Grid
        {
            RowDefinitions = new RowDefinitions("Auto,Auto,Auto,Auto,Auto,Auto"),
            ColumnDefinitions = new ColumnDefinitions("130,*,*,*,*"),
            RowSpacing = 10,
            ColumnSpacing = 10
        };

        string[] modes = { "150cc", "200cc", "150cc Feather", "200cc Feather" };
        grid.Children.Add(new TextBlock
        {
            Text = "Expert ghost files",
            FontSize = 20,
            FontWeight = FontWeight.SemiBold
        });

        var trackHeader = new TextBlock
        {
            Text = "Track",
            Foreground = Brushes.Gray,
            FontWeight = FontWeight.SemiBold,
            VerticalAlignment = VerticalAlignment.Center
        };
        Grid.SetRow(trackHeader, 1);
        grid.Children.Add(trackHeader);

        for (int mode = 0; mode < modes.Length; mode++)
        {
            var header = new TextBlock
            {
                Text = modes[mode],
                Foreground = Brushes.Gray,
                FontWeight = FontWeight.SemiBold,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetRow(header, 1);
            Grid.SetColumn(header, mode + 1);
            grid.Children.Add(header);
        }

        for (int track = 0; track < 4; track++)
        {
            var trackLabel = new TextBlock
            {
                Text = $"Track {track + 1}",
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetRow(trackLabel, track + 2);
            grid.Children.Add(trackLabel);

            for (int mode = 0; mode < 4; mode++)
            {
                var input = new TextBox { Watermark = "RKG name (no extension)" };
                ghostBoxes[track, mode] = input;
                int row = track;
                int column = mode;
                input.TextChanged += (_, _) =>
                {
                    if (!refreshing && cups.Count > curCup)
                        cups[curCup].tracks[row].expertFileNames[column] = input.Text ?? "";
                };

                Grid.SetRow(input, track + 2);
                Grid.SetColumn(input, mode + 1);
                grid.Children.Add(input);
            }
        }

        var note = new TextBlock
        {
            Text = "Place ghost files in input/150Experts, input/200Experts, input/150FeaExperts, or input/200FeaExperts.",
            Foreground = Brushes.Gray,
            FontSize = 12,
            TextWrapping = TextWrapping.Wrap
        };
        Grid.SetRow(note, 0);
        Grid.SetColumnSpan(note, 5);
        grid.Children.Add(note);
        return new ScrollViewer { Content = grid };
    }

    private Control BuildOptionsPage()
    {
        var grid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("190,300,*"),
            RowDefinitions = new RowDefinitions("Auto,Auto,Auto,Auto,Auto,Auto,Auto,Auto,Auto,Auto"),
            ColumnSpacing = 12,
            RowSpacing = 10
        };

        AddOptionRow(grid, 0, "Distribution folder", modFolderBox, "Required; max 12 characters");
        AddOptionRow(grid, 1, "Creation date", dateBox, "Used in the in-game menu text");
        AddOptionRow(grid, 2, "Wiimmfi region ID", wiimmfiBox, "Required for a valid distribution");
        AddOptionRow(grid, 3, "100cc / 200cc probability", cc100Box, "Percentage");
        AddOptionRow(grid, 4, "150cc probability", cc150Box, "Percentage; mirror is calculated automatically");
        AddOptionRow(grid, 5, "Host Always Wins timer", hawTimerBox, "1–60 seconds");

        trackBlockingBox.ItemsSource = trackBlockingNames;
        trackBlockingBox.SelectedIndex = 0;
        AddOptionRow(grid, 6, "Track blocking", trackBlockingBox, "Prevent recently played tracks from repeating");
        var flags = new WrapPanel { Orientation = Orientation.Horizontal };
        flags.Children.Add(trophiesBox);
        flags.Children.Add(cc200Box);
        flags.Children.Add(umtBox);
        flags.Children.Add(featherBox);
        flags.Children.Add(megaTcBox);
        Grid.SetRow(flags, 7);
        Grid.SetColumnSpan(flags, 3);
        grid.Children.Add(flags);

        modFolderBox.TextChanged += (_, _) =>
        {
            if (!refreshing) parameters.modFolderName = modFolderBox.Text ?? "";
        };
        dateBox.TextChanged += (_, _) =>
        {
            if (!refreshing) date = dateBox.Text ?? "";
        };
        wiimmfiBox.TextChanged += (_, _) =>
        {
            if (!refreshing && int.TryParse(wiimmfiBox.Text, out int region))
                parameters.wiimmfiRegion = region;
        };
        cc100Box.TextChanged += (_, _) => UpdateProbabilities();
        cc150Box.TextChanged += (_, _) => UpdateProbabilities();
        hawTimerBox.TextChanged += (_, _) =>
        {
            if (!refreshing && byte.TryParse(hawTimerBox.Text, out byte timer))
                parameters.chooseNextTrackTimer = (byte)Math.Clamp(timer, (byte)1, (byte)60);
        };
        trackBlockingBox.SelectionChanged += (_, _) =>
        {
            if (!refreshing && trackBlockingBox.SelectedIndex >= 0)
                parameters.trackBlocking = trackBlockingValues[trackBlockingBox.SelectedIndex];
        };
        trophiesBox.IsCheckedChanged += (_, _) => parameters.hasTTTrophies = trophiesBox.IsChecked == true;
        cc200Box.IsCheckedChanged += (_, _) => parameters.has200cc = cc200Box.IsChecked == true;
        umtBox.IsCheckedChanged += (_, _) => parameters.hasUMTs = umtBox.IsChecked == true;
        featherBox.IsCheckedChanged += (_, _) => parameters.hasFeather = featherBox.IsChecked == true;
        megaTcBox.IsCheckedChanged += (_, _) => parameters.hasMegaTC = megaTcBox.IsChecked == true;

        return new ScrollViewer { Content = grid };
    }

    private static void AddOptionRow(Grid grid, int row, string labelText, Control control, string hint)
    {
        var label = new TextBlock { Text = labelText, VerticalAlignment = VerticalAlignment.Center, Foreground = Brushes.Gray };
        var description = new TextBlock { Text = hint, VerticalAlignment = VerticalAlignment.Center, Foreground = Brushes.Gray, FontSize = 11 };
        Grid.SetRow(label, row);
        Grid.SetRow(control, row);
        Grid.SetColumn(control, 1);
        Grid.SetRow(description, row);
        Grid.SetColumn(description, 2);
        grid.Children.Add(label);
        grid.Children.Add(control);
        grid.Children.Add(description);
    }

    private void RefreshCup()
    {
        if (cups.Count == 0)
            return;

        refreshing = true;
        curCup = (ushort)Math.Clamp(curCup, 0, cups.Count - 1);
        Cup cup = cups[curCup];

        cupSelector.ItemsSource = cups.Select((item, index) => $"{index + 1:000} · {item.name}").ToArray();
        cupSelector.SelectedIndex = curCup;
        cupCountBox.Text = ctsCupCount.ToString(CultureInfo.InvariantCulture);
        selectedCupTitle.Text = $"Cup {curCup + 1} of {ctsCupCount}";
        cupNameBox.Text = cup.name;
        cupIconBox.Text = cup.iconName;

        trackRows.Children.Clear();
        trackRows.Children.Add(BuildTrackHeader());

        for (int i = 0; i < 4; i++)
        {
            trackRows.Children.Add(BuildTrackRow(i, cup.tracks[i]));
        }

        for (int track = 0; track < 4; track++)
            for (int mode = 0; mode < 4; mode++)
                ghostBoxes[track, mode].Text = cup.tracks[track].expertFileNames[mode] ?? "";

        modFolderBox.Text = parameters.modFolderName;
        dateBox.Text = date;
        wiimmfiBox.Text = parameters.wiimmfiRegion < 0 ? "" : parameters.wiimmfiRegion.ToString(CultureInfo.InvariantCulture);
        cc100Box.Text = parameters.prob100cc.ToString(CultureInfo.InvariantCulture);
        cc150Box.Text = parameters.prob150cc.ToString(CultureInfo.InvariantCulture);
        hawTimerBox.Text = parameters.chooseNextTrackTimer.ToString(CultureInfo.InvariantCulture);
        trackBlockingBox.SelectedIndex = Array.IndexOf(trackBlockingValues, (ushort)parameters.trackBlocking);
        trophiesBox.IsChecked = parameters.hasTTTrophies;
        cc200Box.IsChecked = parameters.has200cc;
        umtBox.IsChecked = parameters.hasUMTs;
        featherBox.IsChecked = parameters.hasFeather;
        megaTcBox.IsChecked = parameters.hasMegaTC;

        refreshing = false;
    }

    private Control BuildTrackHeader()
    {
        var grid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("50,140,2*,1.5*,120,120,120"),
            ColumnSpacing = 8
        };
        string[] labels = { "#", "Course slot", "SZS filename", "Track name", "Author", "Version", "Music slot" };
        for (int i = 0; i < labels.Length; i++)
        {
            var label = new TextBlock { Text = labels[i], FontWeight = FontWeight.SemiBold, Foreground = Brushes.Gray };
            Grid.SetColumn(label, i);
            grid.Children.Add(label);
        }
        return grid;
    }

    private Control BuildTrackRow(int index, Cup.Track track)
    {
        var grid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("50,140,2*,1.5*,120,120,120,110"),
            ColumnSpacing = 8
        };

        var number = new Border
        {
            Background = new SolidColorBrush(Color.FromRgb(46, 48, 54)),
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(8),
            Child = new TextBlock { Text = (index + 1).ToString(), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
        };
        var slot = new ComboBox { ItemsSource = PulsarGame.MarioKartWii.idxToFullNames, MinWidth = 130 };
        slot.SelectedIndex = Array.IndexOf(PulsarGame.MarioKartWii.idxToCourseId, track.main.slot);
        slot.SelectionChanged += (_, _) =>
        {
            if (!refreshing && slot.SelectedIndex >= 0)
                track.main.slot = PulsarGame.MarioKartWii.idxToCourseId[slot.SelectedIndex];
        };

        var file = new TextBox { Text = track.main.fileName == Cup.defaultFile ? "" : track.main.fileName, Watermark = "Track file without .szs" };
        file.TextChanged += (_, _) => track.main.fileName = string.IsNullOrWhiteSpace(file.Text) ? Cup.defaultFile : file.Text.Trim();
        var name = new TextBox { Text = track.main.trackName == Cup.defaultTrack ? "" : track.main.trackName, Watermark = "Track display name" };
        name.TextChanged += (_, _) => track.main.trackName = string.IsNullOrWhiteSpace(name.Text) ? Cup.defaultTrack : name.Text.Trim();
        var author = new TextBox { Text = track.main.authorName == Cup.defaultAuthor ? "" : track.main.authorName, Watermark = "Author" };
        author.TextChanged += (_, _) => track.main.authorName = string.IsNullOrWhiteSpace(author.Text) ? Cup.defaultAuthor : author.Text.Trim();
        var version = new TextBox { Text = track.main.versionName == Cup.defaultVersion ? "" : track.main.versionName, Watermark = "Optional" };
        version.TextChanged += (_, _) => track.main.versionName = version.Text?.Trim() ?? "";
        var music = new ComboBox { ItemsSource = PulsarGame.MarioKartWii.musicIdxToFullNames, MinWidth = 115 };
        music.SelectedIndex = Array.IndexOf(PulsarGame.MarioKartWii.musicIdxToCourseId, track.main.musicSlot);
        music.SelectionChanged += (_, _) =>
        {
            if (!refreshing && music.SelectedIndex >= 0)
                track.main.musicSlot = PulsarGame.MarioKartWii.musicIdxToCourseId[music.SelectedIndex];
        };

        var variants = new Button
        {
            Content = $"Variants ({track.variants.Count})",
            MinWidth = 104
        };
        variants.Command = new RelayCommand(() => ShowVariantEditor(index, track, variants));

        Control[] controls = { number, slot, file, name, author, version, music, variants };
        for (int i = 0; i < controls.Length; i++)
        {
            Grid.SetColumn(controls[i], i);
            grid.Children.Add(controls[i]);
        }

        return new Border
        {
            Background = new SolidColorBrush(Color.FromRgb(35, 37, 43)),
            BorderBrush = new SolidColorBrush(Color.FromRgb(60, 63, 70)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(9),
            Child = grid
        };
    }

    private void ShowVariantEditor(int trackIndex, Cup.Track track, Button sourceButton)
    {
        var editor = new Window
        {
            Title = $"Track {trackIndex + 1} Variants",
            Width = 1040,
            Height = 650,
            MinWidth = 800,
            MinHeight = 480,
            WindowStartupLocation = WindowStartupLocation.CenterOwner
        };

        var root = new Grid
        {
            RowDefinitions = new RowDefinitions("Auto,Auto,*,Auto"),
            Margin = new Thickness(18),
            RowSpacing = 12
        };

        var summary = new TextBlock
        {
            Text = "Create alternate versions of this track. Pulsar supports up to eight variants per track.",
            Foreground = Brushes.Gray,
            TextWrapping = TextWrapping.Wrap
        };
        root.Children.Add(summary);

        var commonNameRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 };
        commonNameRow.Children.Add(new TextBlock { Text = "Shared track name", VerticalAlignment = VerticalAlignment.Center });
        var commonName = new TextBox
        {
            Width = 340,
            Text = track.commonName ?? "",
            Watermark = "Name shown for the track group"
        };
        commonName.TextChanged += (_, _) => track.commonName = commonName.Text ?? "";
        commonNameRow.Children.Add(commonName);
        Grid.SetRow(commonNameRow, 1);
        root.Children.Add(commonNameRow);

        var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        var rows = new StackPanel { Spacing = 8 };
        scroll.Content = rows;
        Grid.SetRow(scroll, 2);
        root.Children.Add(scroll);

        void RefreshRows()
        {
            rows.Children.Clear();
            for (int i = 0; i < track.variants.Count; i++)
            {
                Cup.Track.Variant variant = track.variants[i];
                int rowIndex = i;
                var row = new Grid
                {
                    ColumnDefinitions = new ColumnDefinitions("1.3*,1.6*,*,*,130,130,Auto"),
                    ColumnSpacing = 8
                };

                var fileName = new TextBox
                {
                    Text = variant.fileName == Cup.defaultFile ? "" : variant.fileName,
                    Watermark = "SZS filename"
                };
                fileName.TextChanged += (_, _) => variant.fileName = string.IsNullOrWhiteSpace(fileName.Text) ? Cup.defaultFile : fileName.Text.Trim();

                var trackName = new TextBox
                {
                    Text = variant.trackName == Cup.defaultTrack ? "" : variant.trackName,
                    Watermark = "Display name"
                };
                trackName.TextChanged += (_, _) => variant.trackName = string.IsNullOrWhiteSpace(trackName.Text) ? Cup.defaultTrack : trackName.Text.Trim();

                var authorName = new TextBox
                {
                    Text = variant.authorName == Cup.defaultAuthor ? "" : variant.authorName,
                    Watermark = "Author"
                };
                authorName.TextChanged += (_, _) => variant.authorName = string.IsNullOrWhiteSpace(authorName.Text) ? Cup.defaultAuthor : authorName.Text.Trim();

                var versionName = new TextBox
                {
                    Text = variant.versionName == Cup.defaultVersion ? "" : variant.versionName,
                    Watermark = "Version"
                };
                versionName.TextChanged += (_, _) => variant.versionName = versionName.Text?.Trim() ?? "";

                var courseSlot = new ComboBox
                {
                    ItemsSource = PulsarGame.MarioKartWii.idxToFullNames,
                    SelectedIndex = Array.IndexOf(PulsarGame.MarioKartWii.idxToCourseId, variant.slot)
                };
                courseSlot.SelectionChanged += (_, _) =>
                {
                    if (courseSlot.SelectedIndex >= 0)
                        variant.slot = PulsarGame.MarioKartWii.idxToCourseId[courseSlot.SelectedIndex];
                };

                var musicSlot = new ComboBox
                {
                    ItemsSource = PulsarGame.MarioKartWii.musicIdxToFullNames,
                    SelectedIndex = Array.IndexOf(PulsarGame.MarioKartWii.musicIdxToCourseId, variant.musicSlot)
                };
                musicSlot.SelectionChanged += (_, _) =>
                {
                    if (musicSlot.SelectedIndex >= 0)
                        variant.musicSlot = PulsarGame.MarioKartWii.musicIdxToCourseId[musicSlot.SelectedIndex];
                };

                var remove = new Button
                {
                    Content = "Remove",
                    Command = new RelayCommand(() =>
                    {
                        if (rowIndex < track.variants.Count)
                        {
                            track.variants.RemoveAt(rowIndex);
                            RefreshRows();
                        }
                    })
                };

                Control[] controls = { fileName, trackName, authorName, versionName, courseSlot, musicSlot, remove };
                for (int column = 0; column < controls.Length; column++)
                {
                    Grid.SetColumn(controls[column], column);
                    row.Children.Add(controls[column]);
                }

                rows.Children.Add(new Border
                {
                    Padding = new Thickness(8),
                    BorderBrush = new SolidColorBrush(Color.FromRgb(60, 63, 70)),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(7),
                    Child = row
                });
            }

            sourceButton.Content = $"Variants ({track.variants.Count})";
        }

        var footer = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto"), ColumnSpacing = 8 };
        var limit = new TextBlock
        {
            Text = $"{track.variants.Count}/8 variants",
            VerticalAlignment = VerticalAlignment.Center,
            Foreground = Brushes.Gray
        };
        var add = new Button
        {
            Content = "Add variant",
            Command = new RelayCommand(() =>
            {
                if (track.variants.Count >= 8)
                {
                    SetStatus("Pulsar supports up to eight variants per track.");
                    return;
                }

                track.variants.Add(new Cup.Track.Variant());
                RefreshRows();
                limit.Text = $"{track.variants.Count}/8 variants";
            })
        };
        var close = new Button { Content = "Done", Command = new RelayCommand(editor.Close) };
        footer.Children.Add(limit);
        footer.Children.Add(add);
        Grid.SetColumn(add, 1);
        footer.Children.Add(close);
        Grid.SetColumn(close, 2);
        Grid.SetRow(footer, 3);
        root.Children.Add(footer);

        editor.Content = root;
        editor.Closed += (_, _) => sourceButton.Content = $"Variants ({track.variants.Count})";
        RefreshRows();
        editor.Show(this);
    }

    private void UpdateProbabilities()
    {
        if (refreshing)
            return;
        if (uint.TryParse(cc100Box.Text, out uint p100) && uint.TryParse(cc150Box.Text, out uint p150) && p100 + p150 <= 100)
        {
            parameters.prob100cc = p100;
            parameters.prob150cc = p150;
            parameters.probMirror = 100 - p100 - p150;
        }
    }

    private void AddCup()
    {
        if (cups.Count >= 1000)
        {
            SetStatus("Pulsar supports a maximum of 1,000 cups.");
            return;
        }

        cups.Add(new Cup((uint)cups.Count));
        ctsCupCount = (ushort)cups.Count;
        curCup = (ushort)(cups.Count - 1);
        RefreshCup();
    }

    private void RemoveCup()
    {
        if (cups.Count <= 1)
            return;

        cups.RemoveAt(curCup);
        ctsCupCount = (ushort)cups.Count;
        for (int i = 0; i < cups.Count; i++)
            cups[i].idx = (uint)i;
        curCup = (ushort)Math.Min(curCup, cups.Count - 1);
        RefreshCup();
    }

    private void SetCupCount()
    {
        if (!ushort.TryParse(cupCountBox.Text, out ushort target) || target < 1 || target > 1000)
        {
            SetStatus("Cup count must be between 1 and 1,000.");
            RefreshCup();
            return;
        }

        while (cups.Count < target)
            cups.Add(new Cup((uint)cups.Count));
        while (cups.Count > target)
            cups.RemoveAt(cups.Count - 1);
        ctsCupCount = target;
        curCup = (ushort)Math.Min(curCup, cups.Count - 1);
        RefreshCup();
    }

    private async Task ChooseCupIconAsync()
    {
        var selected = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Choose a cup icon",
            AllowMultiple = false,
            FileTypeFilter = new[] { new FilePickerFileType("PNG images") { Patterns = new[] { "*.png" } } }
        });

        if (selected.Count == 0)
            return;

        string source = selected[0].Path.LocalPath;
        string fileName = Path.GetFileName(source);
        string destination = Path.Combine(workspace, "input", "CupIcons", fileName);
        File.Copy(source, destination, true);
        cupIconBox.Text = fileName;
        cups[curCup].iconName = fileName;
        SetStatus($"Added cup icon {fileName}.");
    }

    private async Task AddTracksAsync()
    {
        var selected = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Add Mario Kart Wii SZS track files",
            AllowMultiple = true,
            FileTypeFilter = new[] { new FilePickerFileType("SZS tracks") { Patterns = new[] { "*.szs" } } }
        });

        int copied = 0;
        foreach (var file in selected)
        {
            string source = file.Path.LocalPath;
            if (!File.Exists(source))
                continue;
            string destination = Path.Combine(workspace, "input", Path.GetFileName(source));
            File.Copy(source, destination, true);
            copied++;
        }

        SetStatus(copied == 0 ? "No SZS files were added." : $"Added {copied} track file(s) to the input folder.");
    }

    private async Task ImportConfigAsync()
    {
        var selected = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Import a Pulsar config",
            AllowMultiple = false,
            FileTypeFilter = new[] { new FilePickerFileType("Pulsar config") { Patterns = new[] { "*.pul" } } }
        });

        if (selected.Count == 0)
            return;

        try
        {
            byte[] raw = await File.ReadAllBytesAsync(selected[0].Path.LocalPath);
            var importer = new Importer(this, raw);
            Result result = importer.Import();
            if (result == Result.Success)
            {
                ctsCupCount = importer.ctsCupCount;
                date = importer.date;
                Array.Copy(importer.regsExperts, regsExperts, regsExperts.Length);
                curCup = 0;
                RefreshCup();
                SetStatus($"Imported {ctsCupCount} cups from {Path.GetFileName(selected[0].Path.LocalPath)}.");
            }
            else
            {
                SetStatus($"Import failed: {result}. {importer.error}");
            }
        }
        catch (Exception ex)
        {
            SetStatus($"Import failed: {ex.Message}");
        }
    }

    private async Task BuildAsync(Builder.BuildParams buildParams, bool createXml)
    {
        SetCupCount();
        if (string.IsNullOrWhiteSpace(parameters.modFolderName))
        {
            SetStatus("Enter a distribution folder name in Distribution settings.");
            return;
        }
        if (string.IsNullOrWhiteSpace(date))
        {
            SetStatus("Enter a creation date in Distribution settings.");
            return;
        }
        if (parameters.wiimmfiRegion < 0)
        {
            SetStatus("Enter a Wiimmfi region ID in Distribution settings.");
            return;
        }
        if (!ToolPaths.Exists("wbmgt") || !ToolPaths.Exists("wszst") || !ToolPaths.Exists("wimgt"))
        {
            SetStatus("The bundled Wiimm SZS tools are missing. The pack builder cannot run yet.");
            return;
        }

        SetStatus("Building distribution…");
        try
        {
            var builder = new Builder(this, buildParams, createXml);
            Result result = await Task.Run(builder.Build);
            if (result == Result.Success)
                SetStatus($"Build succeeded. Output: {Path.Combine(workspace, "output", parameters.modFolderName)}");
            else
                SetStatus($"Build failed: {result}. {builder.error}");
        }
        catch (Exception ex)
        {
            SetStatus($"Build failed: {ex}");
        }
    }

    private void SetStatus(string text)
    {
        statusText.Text = text;
    }

    public (string[], string[]) SortTracks()
    {
        // Keep the original Pulsar v3 contract: item 1 is the alphabetized
        // track-name table; item 2 is the cup-order table. Builder uses this
        // pair to write each alphabetized entry's original track index.
        string[] indexedArray = new string[ctsCupCount * 4];
        for (int cupIndex = 0; cupIndex < ctsCupCount; cupIndex++)
        {
            Cup cup = cups[cupIndex];
            for (int trackIndex = 0; trackIndex < 4; trackIndex++)
            {
                Cup.Track.Variant main = cup.tracks[trackIndex].main;
                indexedArray[cup.idx * 4 + trackIndex] =
                    main.trackName + (main.versionName == Cup.defaultVersion ? "" : $" {main.versionName}");
            }
        }

        string[] sortedArray = indexedArray
            .OrderBy(name => System.Text.RegularExpressions.Regex.Replace(name, @"\\[mMxzuc]{.*?}", "").Trim(),
                StringComparer.InvariantCultureIgnoreCase)
            .ToArray();

        return (sortedArray, indexedArray);
    }
}
