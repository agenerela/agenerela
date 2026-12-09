using System;
using System.Collections.Generic;
using System.Linq;
using GreyBoxStrategy.Replay;
using UnityEngine;
using UnityEngine.UIElements;

namespace GreyBoxStrategy.Realm
{
    /// <summary>What the New game page chose.</summary>
    public sealed class NewGameChoice
    {
        public bool Rule;
        public string Country = "kesh";
        public string Model = "qwen3.5:4b";
        public int Seed = 101;
        /// <summary>
        /// A generated world instead of the Classic board, drawn by code, in all three ways of playing. On by default since
        /// 15 November (the lead's call); Classic stays a choice.
        /// </summary>
        public bool Generated = true;
        public MapSize Size = MapSize.Medium;
        public LandShape Shape = LandShape.Continent;
        /// <summary>A generated world's countries; 0 is the size's own number (<see cref="MapSettings.DefaultCountries"/>).</summary>
        public int Countries;
        /// <summary>On a generated world, the realm you rule, in seat order: its name comes with the world.</summary>
        public int Slot;
        /// <summary>The rules' scripted rulers instead of models: a replay made at once, no server; in rule mode, stand-ins through the same agents.</summary>
        public bool Scripted;

        /// <summary>"off", or a storyteller preset's name (<see cref="StorytellerSettings.Presets"/>).</summary>
        public string Storyteller = StoryArms.DefaultPreset;
        /// <summary>
        /// Rules v2's writs turn: armies as pieces, occupation and treaties (R1). The default since 15 November, with the
        /// generated world: model rulers play a generated world only on the writs turn. The one-move game stays a choice.
        /// </summary>
        public bool Writs = true;
        /// <summary>R3 on the writs turn: pikes, riders and bows, and the counter rule (<see cref="GameRules.UnitTypes"/>). On by default (15 November).</summary>
        public bool UnitTypes = true;
        /// <summary>R3 on the writs turn: a general with traits for every army (<see cref="GameRules.Generals"/>). On by default (15 November).</summary>
        public bool Generals = true;
        /// <summary>R3 on the writs turn: land with forts is besieged over turns (<see cref="GameRules.Sieges"/>). On by default (15 November).</summary>
        public bool Sieges = true;
        /// <summary>R3 on the writs turn: armies carry stores and go hungry abroad (<see cref="GameRules.Supply"/>). On by default (15 November).</summary>
        public bool Supply = true;
        /// <summary>Rule mode with model rulers: a model on your own seat proposes each turn's plan (the lead's answer 29). On by default.</summary>
        public bool Advisor = true;
        /// <summary>Whether this choice starts the advisor: ruling, on the writs turn, with model rulers.</summary>
        public bool AdvisorFor => Rule && Writs && !Scripted && Advisor;
        /// <summary>Rule mode on the writs turn: your writs a turn without the rules' cap (<see cref="GameRules.UnlimitedWrits"/>). Off by default.</summary>
        public bool UnlimitedWrits;
        /// <summary>Whether this choice gives you unlimited writs: only when you rule, on the writs turn.</summary>
        public bool YourWritsUnlimited => Rule && Writs && UnlimitedWrits;
        /// <summary>Free orders (<see cref="GameRules.FreeOrders"/>): no writs, as many court orders as gold allows. On by default since 9 December (the lead's call).</summary>
        public bool FreeOrders = true;
        /// <summary>Whether this choice plays free orders: only when you rule, on the writs turn.</summary>
        public bool YourFreeOrders => Rule && Writs && FreeOrders;
        /// <summary>The writs game's victory preset: <see cref="GameSetup.ConquestPreset"/> or <see cref="GameSetup.DominationPreset"/>.</summary>
        public string Victory = GameSetup.ConquestPreset;
        /// <summary>Rule mode: your ruler in your own words, for the portrait and the advisor's persona; empty for the game's own.</summary>
        public string RulerPersona = "";
        /// <summary>Rule mode: your banner in your own words, for the painted banner; empty for the game's own.</summary>
        public string RulerBanner = "";

        /// <summary>How many countries a generated world of these settings has.</summary>
        public int CountriesFor() => Countries > 0 ? Countries : MapSettings.DefaultCountries(Size);

        /// <summary>
        /// Which game these choices start: either world, the writs turn or the one-move game, watched as a replay,
        /// watched live or ruled. <paramref name="why"/> says why not when the route is <see cref="NewGameRoute.None"/>.
        /// </summary>
        public NewGameRoute Route(out string why)
        {
            why = null;
            if (Generated)
            {
                string bad = new MapSettings { Size = Size, Shape = Shape }.WhyInvalid(CountriesFor());
                if (bad != null) { why = "Not this world: " + bad + "."; return NewGameRoute.None; }
                if (Writs) return Rule ? NewGameRoute.WorldRule : Scripted ? NewGameRoute.WorldReplay : NewGameRoute.WorldLive;
                if (!Rule && Scripted) return NewGameRoute.WorldReplay;
                why = "A generated world plays the writs turn, or the one-move game as a scripted replay: choose Writs and armies.";
                return NewGameRoute.None;
            }
            if (Writs) return Rule ? (Scripted ? NewGameRoute.ClassicWritsRuleScripted : NewGameRoute.ClassicWritsRule) : Scripted ? NewGameRoute.ClassicWritsReplay : NewGameRoute.ClassicWritsLive;
            return Rule ? (Scripted ? NewGameRoute.ClassicRuleScripted : NewGameRoute.ClassicRule) : Scripted ? NewGameRoute.ClassicReplay : NewGameRoute.ClassicLive;
        }
    }

    /// <summary>The games New game can start.</summary>
    public enum NewGameRoute
    {
        None,
        /// <summary>A generated world: you rule a realm, its scripted replay, or model rulers live.</summary>
        WorldRule, WorldReplay, WorldLive,
        ClassicWritsRule, ClassicWritsRuleScripted, ClassicWritsReplay, ClassicWritsLive,
        ClassicRule, ClassicRuleScripted, ClassicReplay, ClassicLive,
    }

    /// <summary>What the settings page needs to know about the screen it runs on.</summary>
    public sealed class DisplayInfo
    {
        /// <summary>In the editor the Game view decides the size and mode; the page says so instead of offering them.</summary>
        public bool InEditor;
        public List<Vector2Int> Resolutions = new List<Vector2Int>();
        public Vector2Int Native;
        /// <summary>What automatic UI scale gives on this screen now.</summary>
        public float AutoScale = 1;
    }

    /// <summary>
    /// The menus, over the painted map: New game, Settings, the pause menu (Esc in a game), the
    /// display countdown, and a notice line. The title screen and its other windows are in
    /// <c>ScreenUI.StartMenu.cs</c>.
    /// </summary>
    public sealed partial class ScreenUI
    {
        private VisualElement menu, notice;
        private Label menuStatus, noticeText;
        private Button startButton;

        /// <summary>What Esc does on the page that is open: back one page, or resume. Null when no page is open.</summary>
        public Action MenuBack { get; private set; }
        public bool MenuOpen => menu != null;

        private VisualElement Page(string cls, Action back)
        {
            HideMenu();
            SoundManager.Play(SoundCues.PanelOpen); // a window opens
            menu = new VisualElement(); menu.AddToClassList("menu-veil");
            var card = new VisualElement(); card.AddToClassList("panel"); card.AddToClassList("menu"); card.AddToClassList(cls);
            menu.Add(card);
            Root.Add(menu);
            MenuBack = back;
            // A tall page scrolls inside the card at 1366 x 768 rather than squeezing its fields.
            var scroll = new ScrollView(ScrollViewMode.Vertical); scroll.AddToClassList("menu-scroll");
            card.Add(scroll);
            return scroll.contentContainer;
        }

        public void HideMenu() { menu?.RemoveFromHierarchy(); menu = null; MenuBack = null; menuStatus = null; newGameModelStatus = null; ClearMenuItems(); }

        private static Button BigButton(string text, string note, Action pressed)
        {
            var b = new Button(pressed) { userData = new MenuEntry { Note = note, Press = pressed } }; b.AddToClassList("menu-big");
            b.Add(new Label(text) { pickingMode = PickingMode.Ignore });
            if (note != null) { var n = new Label(note) { pickingMode = PickingMode.Ignore }; n.AddToClassList("menu-big-note"); b.Add(n); }
            return b;
        }

        private static string WatchNote(bool writs) => writs
            ? "The rulers play the writs turn, a court and a marshal each; you follow, inspect and pause"
            : "The rulers play with personas; you follow, inspect and pause";

        private static Label Heading(string text) { var l = new Label(text); l.AddToClassList("menu-head"); return l; }

        private static readonly string[] Ordinals = { "First", "Second", "Third", "Fourth", "Fifth", "Sixth", "Seventh", "Eighth", "Ninth", "Tenth" };
        private static string Ordinal(int n) => n >= 1 && n <= Ordinals.Length ? Ordinals[n - 1] : n + "th";

        private static VisualElement Row(params VisualElement[] items)
        {
            var r = new VisualElement(); r.AddToClassList("menu-row");
            foreach (var i in items) r.Add(i);
            return r;
        }

        // ---- New game ----

        /// <summary>The names of New game's four groups, as its tabs show them.</summary>
        public static readonly string[] NewGameGroups = { "World", "Rivals", "Rules", "Model" };

        private readonly Dictionary<string, (Button tab, VisualElement page)> newGameTabs = new Dictionary<string, (Button, VisualElement)>();

        /// <summary>For the Unity CLI and the tests: New game's tabs, and the one that is open.</summary>
        public (List<string> tabs, string open) NewGameTabs() =>
            (newGameTabs.Keys.ToList(), newGameTabs.FirstOrDefault(t => t.Value.tab.ClassListContains("on")).Key);

        /// <summary>Opens one of New game's groups. False when New game is not open or has no such group.</summary>
        public bool ShowNewGameTab(string name)
        {
            if (menu == null || !newGameTabs.ContainsKey(name)) return false;
            foreach (var t in newGameTabs)
            {
                t.Value.tab.EnableInClassList("on", t.Key == name);
                t.Value.page.style.display = t.Key == name ? DisplayStyle.Flex : DisplayStyle.None;
            }
            return true;
        }

        /// <summary>
        /// New game as a framed window: how you play on top, then four groups behind tabs (the world, your rivals and
        /// their personas, the rules, the model), and Start at its foot whichever group is open.
        /// </summary>
        public void ShowNewGame(NewGameChoice choice, Action<NewGameChoice> start, Action back, string heading = "NEW GAME")
        {
            var window = Page("newgame", back);
            window.Add(Heading(heading));
            // What is always in view: the mode. The groups follow, one at a time.
            var card = new VisualElement();
            window.Add(card);
            var tabBar = new VisualElement(); tabBar.AddToClassList("ktabs"); tabBar.AddToClassList("ng-tabs");
            window.Add(tabBar);
            newGameTabs.Clear();
            var groups = new Dictionary<string, VisualElement>();
            foreach (string g in NewGameGroups)
            {
                string name = g;
                var tab = new Button(() => ShowNewGameTab(name)) { text = g }; tab.AddToClassList("ktab"); tab.AddToClassList("ng-tab");
                tabBar.Add(tab);
                var page = new VisualElement(); page.AddToClassList("ng-group");
                window.Add(page);
                groups[g] = page;
                newGameTabs[g] = (tab, page);
            }
            VisualElement worldG = groups["World"], rivalsG = groups["Rivals"], rulesG = groups["Rules"], modelG = groups["Model"];

            card.Add(Section2("MODE"));
            var watchB = BigButton("Watch", WatchNote(choice.Writs), null);
            var ruleB = BigButton("Rule", "You rule one country against the others", null);
            var crests = new VisualElement(); crests.AddToClassList("menu-row");
            Button scriptedB = null;
            void Mode(bool rule)
            {
                choice.Rule = rule;
                watchB.EnableInClassList("pick", !rule); ruleB.EnableInClassList("pick", rule);
                if (scriptedB != null) scriptedB.text = ScriptedLabel(rule);
                crests.SetEnabled(rule);
                rivalsG.Q("describe-ruler")?.SetEnabled(rule);
            }
            watchB.clicked += () => Mode(false); ruleB.clicked += () => Mode(true);
            var modes = Row(watchB, ruleB); modes.AddToClassList("menu-modes"); card.Add(modes);

            rivalsG.Add(Section2("YOUR REALM", "the realm you rule, when you rule"));
            // The Classic five by name; on a generated world, its realms by seat, in the colours they will wear:
            // their names come with the world.
            void Crests()
            {
                crests.Clear();
                if (!choice.Generated)
                {
                    foreach (var id in CountryLook.Standard.Keys)
                    {
                        var look = CountryLook.Standard[id];
                        var cb = new Button { tooltip = $"Rule {look.Name}" }; cb.AddToClassList("menu-crest");
                        cb.Add(new Crest(look, 22)); cb.Add(new Label(look.Name));
                        string country = id;
                        cb.clicked += () => { choice.Country = country; foreach (var x in crests.Children()) x.RemoveFromClassList("pick"); cb.AddToClassList("pick"); };
                        if (id == choice.Country) cb.AddToClassList("pick");
                        crests.Add(cb);
                    }
                    return;
                }
                int n = choice.CountriesFor();
                choice.Slot = Math.Min(choice.Slot, n - 1);
                for (int i = 0; i < n; i++)
                {
                    var rgb = GreyBoxStrategy.Chart.ChartPalette.Owner(i);
                    var look = new CountryLook { Id = "slot" + i, Name = Ordinal(i + 1), Colour = new Color32(rgb[0], rgb[1], rgb[2], 255), Charge = (Charge)(i % 5), Slot = i };
                    var cb = new Button { tooltip = $"Rule the realm in this colour, the {Ordinal(i + 1).ToLowerInvariant()} seat: its name comes with the world" }; cb.AddToClassList("menu-crest");
                    cb.Add(new Crest(look, 22)); cb.Add(new Label(look.Name));
                    int slot = i;
                    cb.clicked += () => { choice.Slot = slot; foreach (var x in crests.Children()) x.RemoveFromClassList("pick"); cb.AddToClassList("pick"); };
                    if (i == choice.Slot) cb.AddToClassList("pick");
                    crests.Add(cb);
                }
            }
            rivalsG.Add(crests);
            rivalsG.Add(FacePicker());
            // Describe your ruler: your own words paint your portrait and banner (Settings → Painted art), and the
            // line is the persona your advisor speaks in. Empty fields keep the game's own.
            rivalsG.Add(Section2("DESCRIBE YOUR RULER", "in your own words: painted on a generated world, and your advisor's character"));
            var describe = new VisualElement { name = "describe-ruler" };
            var personaField = new TextField("Your ruler") { value = choice.RulerPersona ?? "", maxLength = RulerDescription.PersonaLength, multiline = true, name = "ruler-persona" };
            personaField.AddToClassList("menu-field"); personaField.AddToClassList("describe-field");
            personaField.tooltip = "Who rules: a face, an age, a manner. \"An old one-eyed queen in a fur cloak, patient and cunning.\" Empty: the game's own.";
            var bannerField = new TextField("Your banner") { value = choice.RulerBanner ?? "", maxLength = RulerDescription.BannerLength, name = "ruler-banner" };
            bannerField.AddToClassList("menu-field"); bannerField.AddToClassList("describe-field");
            bannerField.tooltip = "What your banner bears: \"a white wolf's head over three stars\". Its cloth stays your realm's colour. Empty: a beast your realm's name chooses.";
            var describeNote = new Label("Painted by Settings → Painted art (the image server or this machine) when the world is made. Your advisor speaks and counsels as this ruler.");
            describeNote.AddToClassList("src"); describeNote.style.whiteSpace = WhiteSpace.Normal;
            personaField.RegisterValueChangedCallback(e => choice.RulerPersona = e.newValue);
            bannerField.RegisterValueChangedCallback(e => choice.RulerBanner = e.newValue);
            describe.Add(personaField); describe.Add(bannerField); describe.Add(describeNote);
            rivalsG.Add(describe);

            rivalsG.Add(Section2("THE RULERS", "language models on a server, or the rules' own scripted rulers"));
            var rulersNote = new Label(); rulersNote.AddToClassList("src"); rulersNote.style.whiteSpace = WhiteSpace.Normal;
            var model = new TextField("Model") { value = choice.Model }; model.AddToClassList("menu-field");
            var modelNote = new Label(); modelNote.AddToClassList("src"); modelNote.style.whiteSpace = WhiteSpace.Normal;
            var modelLine = new Label(); modelLine.AddToClassList("ng-status");
            VisualElement advisorRow = null; Label advisorNote = null;
            void Rulers(bool scripted)
            {
                choice.Scripted = scripted;
                model.SetEnabled(!scripted);
                // The model's name matters only when models rule.
                model.style.display = scripted ? DisplayStyle.None : DisplayStyle.Flex;
                // The advisor is a model: with scripted rulers there is none, and no switch for it.
                if (advisorRow != null) advisorRow.style.display = advisorNote.style.display = scripted ? DisplayStyle.None : DisplayStyle.Flex;
                modelNote.text = scripted
                    ? "Scripted rulers need no model and no server. Choose Models, live in Rivals to play against language models."
                    : "Every ruler, marshal, advisor and storyteller asks this model, on the server named in the environment the game was started from (AGENERELA_OLLAMA_URL).";
                modelLine.style.display = scripted ? DisplayStyle.None : DisplayStyle.Flex;
                rulersNote.text = scripted
                    ? "Scripted: the rules' own rulers, no model and no server. Watching, the game is made at once and replayed; ruling, they are your rivals and answer through the same agents a model would."
                    : "Models: each ruler is a language model on the server; the game is played as you watch.";
            }
            var rulersRow = Steps("Rulers", new[] { "Models, live", ScriptedLabel(choice.Rule) }, choice.Scripted ? 1 : 0, i => Rulers(i == 1));
            scriptedB = rulersRow.Query<Button>().ToList().Last();
            rivalsG.Add(rulersRow);
            rivalsG.Add(rulersNote);
            advisorNote = new Label(); advisorNote.AddToClassList("src"); advisorNote.style.whiteSpace = WhiteSpace.Normal;
            void AdvisorChoice(int i)
            {
                choice.Advisor = i == 0;
                advisorNote.text = i == 0
                    ? "Advisor on: when you rule on the writs turn, a model on your own seat proposes each turn's orders, and you take them, change them or ignore them. Switch it in the game's menu too."
                    : "Advisor off: you plan every turn alone. Switch it on in the game's menu.";
            }
            advisorRow = Steps("Advisor", new[] { "On", "Off" }, choice.Advisor ? 0 : 1, AdvisorChoice);
            rivalsG.Add(advisorRow);
            rivalsG.Add(advisorNote);
            AdvisorChoice(choice.Advisor ? 0 : 1);
            rivalsG.Add(Section2("THEIR PERSONAS", "each model ruler is dealt one by the seed, and plays and speaks in it"));
            foreach (var persona in GreyBoxStrategy.Personas.All)
            {
                var pr = new VisualElement(); pr.AddToClassList("credit-row");
                var pn = new Label(char.ToUpperInvariant(persona.Id[0]) + persona.Id.Substring(1)); pn.AddToClassList("credit-name"); pr.Add(pn);
                var pd = new Label(persona.Personality); pd.AddToClassList("credit-part"); pr.Add(pd);
                rivalsG.Add(pr);
            }
            rivalsG.Add(Coming("Persona mix", "Which personas rule, and how hard they play"));
            var seed = new IntegerField("Seed") { value = choice.Seed }; seed.AddToClassList("menu-field"); seed.style.maxWidth = 190;
            var dice = new Button(() => seed.value = UnityEngine.Random.Range(1, 10000)) { text = "Roll", tooltip = "A new seed: a new map of events and rolls" }; dice.AddToClassList("tbtn"); dice.style.width = 48;
            modelG.Add(Section2("THE MODEL", "the language model behind every ruler"));
            modelG.Add(Row(model));
            modelG.Add(modelLine);
            modelG.Add(modelNote);
            newGameModelStatus = st => { modelLine.text = st.Line; modelLine.tooltip = st.Detail; foreach (string tone in new[] { "good", "warn", "muted" }) modelLine.EnableInClassList(tone, tone == st.Tone); };
            if (modelStatus != null) newGameModelStatus(modelStatus);
            Rulers(choice.Scripted);

            worldG.Add(Section2("MAP", "the Classic board, or a world made from the seed: any size, every way of playing"));
            var mapNote = new Label(); mapNote.AddToClassList("src"); mapNote.style.whiteSpace = WhiteSpace.Normal;
            var countryOptions = new[] { "By size" }.Concat(Enumerable.Range(GameSetup.MinCountries, GameSetup.MaxCountries - GameSetup.MinCountries + 1).Select(n => n.ToString())).ToArray();
            void MapNote()
            {
                string why = choice.Generated ? new MapSettings { Size = choice.Size, Shape = choice.Shape }.WhyInvalid(choice.CountriesFor()) : null;
                mapNote.text = !choice.Generated ? "Classic: 25 provinces, five realms, the painted board."
                    : why != null ? "Not this one: " + why + "."
                    : $"A {choice.Size.ToString().ToLowerInvariant()} world of about {MapSettings.Provinces(choice.Size)} provinces and {choice.CountriesFor()} realms. Scroll or Page Up and Down to zoom, drag or the arrow keys to pan, Home to see it whole.";
            }
            var sizeRow = Steps("Size", new[] { "Small", "Medium", "Large", "Huge" }, (int)choice.Size, i => { choice.Size = (MapSize)i; MapNote(); Crests(); });
            var shapeRow = Steps("Shape", new[] { "Continent", "Two lands", "Inland sea", "Peninsula", "Long coast" }, (int)choice.Shape, i => { choice.Shape = (LandShape)i; MapNote(); });
            var countriesRow = Steps("Countries", countryOptions, choice.Countries <= 0 ? 0 : choice.Countries - GameSetup.MinCountries + 1,
                i => { choice.Countries = i == 0 ? 0 : i + GameSetup.MinCountries - 1; MapNote(); Crests(); });
            void World(bool generated)
            {
                choice.Generated = generated;
                sizeRow.SetEnabled(generated); shapeRow.SetEnabled(generated); countriesRow.SetEnabled(generated);
                MapNote(); Crests();
            }
            worldG.Add(Steps("World", new[] { "Classic, painted", "Generated, drawn" }, choice.Generated ? 1 : 0, i => World(i == 1)));
            worldG.Add(sizeRow); worldG.Add(shapeRow); worldG.Add(countriesRow); worldG.Add(mapNote);
            worldG.Add(Section2("SEED", "the world, the events and every roll come from it: the same seed is the same game"));
            worldG.Add(Row(seed, dice));
            World(choice.Generated);

            rulesG.Add(Section2("THE TURN", "how a turn plays: armies on the map, land held by force, peace by treaty"));
            // The lead's choice (13 November): both, conquest the default. Lengths are scripted games' (R1b's tuning).
            var victoryNote = new Label(); victoryNote.AddToClassList("src"); victoryNote.style.whiteSpace = WhiteSpace.Normal;
            void Victory(int i)
            {
                choice.Victory = i == 1 ? GameSetup.DominationPreset : GameSetup.ConquestPreset;
                victoryNote.text = i == 1
                    ? "Hold 75%: the first realm to own three provinces in four wins. Shorter: about 63 turns on Classic, 144 on a medium world, in scripted games."
                    : "Conquest: the last realm standing wins, and land changes hands only by treaty. About 78 turns on Classic, 178 on a medium world, in scripted games.";
            }
            var victoryRow = Steps("Victory", new[] { "Conquest", "Hold 75%" }, choice.Victory == GameSetup.DominationPreset ? 1 : 0, Victory);
            Victory(choice.Victory == GameSetup.DominationPreset ? 1 : 0);
            var turnNote = new Label(); turnNote.AddToClassList("src"); turnNote.style.whiteSpace = WhiteSpace.Normal;
            VisualElement storytellerRow = null;
            // Your writs, for rule mode on the writs turn: the rules' count, or no limit, which the rulers never get.
            var writsNote = new Label(); writsNote.AddToClassList("src"); writsNote.style.whiteSpace = WhiteSpace.Normal;
            void YourWrits(int i)
            {
                choice.UnlimitedWrits = i == 1;
                writsNote.text = i == 1
                    ? "Unlimited, when you rule: every army awaiting orders asks you, and your court may give a second order, every turn. The model rulers keep the rules' count."
                    : "As the rules give: a few a turn, more as your realm grows, the same count every ruler has.";
            }
            var writsRow = Steps("Your writs", new[] { "As the rules give", "Unlimited" }, choice.UnlimitedWrits ? 1 : 0, YourWrits);
            YourWrits(choice.UnlimitedWrits ? 1 : 0);
            // R3's armies in depth, each a setting of the rules, for every way of playing on the writs turn.
            var armiesNote = new Label(); armiesNote.AddToClassList("src"); armiesNote.style.whiteSpace = WhiteSpace.Normal;
            void ArmiesNote() => armiesNote.text =
                (choice.UnitTypes ? "Unit types: armies of pikes, riders and bows; pikes beat riders, riders beat bows, bows beat pikes. " : "Unit types off: every soldier is the same. ")
                + (choice.Generals ? "Generals: every army is led by one with a trait, who can gain another or fall. " : "Generals off. ")
                + (choice.Sieges ? "Sieges: land with forts is besieged, two turns a fort, before it falls. " : "Sieges off. ")
                + (choice.Supply ? "Supply: armies carry four turns of stores, refilled at home; with none they starve and fight weaker." : "Supply off.");
            var unitsRow = Steps("Unit types", new[] { "Off", "On" }, choice.UnitTypes ? 1 : 0, i => { choice.UnitTypes = i == 1; ArmiesNote(); });
            var generalsRow = Steps("Generals", new[] { "Off", "On" }, choice.Generals ? 1 : 0, i => { choice.Generals = i == 1; ArmiesNote(); });
            var siegesRow = Steps("Sieges", new[] { "Off", "On" }, choice.Sieges ? 1 : 0, i => { choice.Sieges = i == 1; ArmiesNote(); });
            var supplyRow = Steps("Supply", new[] { "Off", "On" }, choice.Supply ? 1 : 0, i => { choice.Supply = i == 1; ArmiesNote(); });
            ArmiesNote();
            void Turn(bool writs)
            {
                choice.Writs = writs;
                victoryRow.SetEnabled(writs);
                writsRow.SetEnabled(writs && !choice.FreeOrders);
                unitsRow.SetEnabled(writs);
                generalsRow.SetEnabled(writs);
                siegesRow.SetEnabled(writs);
                supplyRow.SetEnabled(writs);
                armiesNote.style.display = writs ? DisplayStyle.Flex : DisplayStyle.None;
                writsNote.style.display = writs ? DisplayStyle.Flex : DisplayStyle.None;
                victoryNote.style.display = writs ? DisplayStyle.Flex : DisplayStyle.None;
                watchB.Q<Label>(className: "menu-big-note").text = WatchNote(writs);

                turnNote.text = writs
                    ? "Writs: each ruler gives a few orders a turn, to its court and to armies awaiting them; armies march, fight and occupy; land changes hands by treaty. Each ruler has a court and a marshal; you watch, or rule one."
                    : "One move: each ruler makes one move a turn, as every measured game so far.";
            }
            rulesG.Add(Steps("Turn", new[] { "One move", "Writs and armies" }, choice.Writs ? 1 : 0, i => Turn(i == 1)));
            rulesG.Add(turnNote);
            rulesG.Add(victoryRow);
            rulesG.Add(victoryNote);
            rulesG.Add(writsRow);
            rulesG.Add(writsNote);
            // Free orders, on by default since 9 December: on, they replace the writs for every ruler, so "Your writs" has nothing to set.
            var freeNote = new Label(); freeNote.AddToClassList("src"); freeNote.style.whiteSpace = WhiteSpace.Normal;
            void Free(int i)
            {
                choice.FreeOrders = i == 1;
                writsRow.SetEnabled(choice.Writs && !choice.FreeOrders);
                freeNote.text = i == 1
                    ? "Free orders: no writs for anyone. Your court gives as many orders as your gold allows and you may order every army; the rivals decide while you plan. Rule mode only: a game you watch keeps the writs turn."
                    : "Off: the writs turn, a few writs a turn for every ruler, as games were played before free orders.";
            }
            var freeRow = Steps("Free orders", new[] { "Off", "On" }, choice.FreeOrders ? 1 : 0, Free);
            Free(choice.FreeOrders ? 1 : 0);
            rulesG.Add(freeRow);
            rulesG.Add(freeNote);
            rulesG.Add(Section2("ARMIES", "the writs turn's four army rules, each on or off"));
            rulesG.Add(unitsRow);
            rulesG.Add(generalsRow);
            rulesG.Add(siegesRow);
            rulesG.Add(supplyRow);
            rulesG.Add(armiesNote);
            Turn(choice.Writs);

            rulesG.Add(Section2("STORYTELLER", "a model that makes things happen: events, dilemmas, tales"));
            var presets = StorytellerSettings.Presets;
            int sel = Math.Max(0, presets.ToList().FindIndex(p => p.Name == choice.Storyteller) + 1);
            var presetNote = new Label(); presetNote.AddToClassList("src"); presetNote.style.whiteSpace = WhiteSpace.Normal;
            void Note(int i) => presetNote.text = i == 0
                ? "Off: the random event table (harvests, bandits, unrest), as every game before 26 November."
                : presets[i - 1].Description + " Dilemmas, events on many, planned tales, and a second call that titles each event.";
            storytellerRow = Steps("Storyteller", new[] { "Off" }.Concat(presets.Select(p => p.Label)).ToArray(), sel,
                i => { choice.Storyteller = i == 0 ? "off" : presets[i - 1].Name; Note(i); });
            rulesG.Add(storytellerRow);
            Note(sel);
            rulesG.Add(presetNote);
            Turn(choice.Writs);

            menuStatus = new Label(); menuStatus.AddToClassList("menu-status"); window.Add(menuStatus);
            var backB = new Button(back) { text = "Back" }; backB.AddToClassList("menu-button"); backB.AddToClassList("quiet");
            startButton = new Button(() => { choice.Model = model.value; choice.Seed = seed.value; start(choice); }) { text = "Start" }; startButton.AddToClassList("menu-button");
            var foot = Row(backB, new VisualElement { style = { flexGrow = 1 } }, startButton); foot.style.marginTop = 10;
            window.Add(foot);
            Mode(choice.Rule);
            ShowNewGameTab(NewGameGroups[0]);
            Ornament();
        }

        private static VisualElement Section2(string title, string note = null)
        {
            var h = new VisualElement(); h.AddToClassList("sec-head"); h.style.marginTop = 10;
            h.Add(new Label(title));
            if (note != null) { var n = new Label(note); n.AddToClassList("sec-note"); h.Add(n); }
            return h;
        }

        private static VisualElement Coming(string name, string what)
        {
            var r = new VisualElement(); r.AddToClassList("menu-coming");
            r.Add(new Label(name) { style = { width = 110, unityFontStyleAndWeight = FontStyle.Bold } });
            r.Add(new Label(what) { style = { flexGrow = 1, flexShrink = 1, whiteSpace = WhiteSpace.Normal } });
            var tag = new Label("COMING"); tag.AddToClassList("tag"); r.Add(tag);
            return r;
        }

        /// <summary>The New game page's status line: why a game cannot start, or that it is starting.</summary>
        public void ShowMenuStatus(string text, bool busy = false)
        {
            if (menuStatus == null) return;
            menuStatus.text = text ?? "";
            menuStatus.EnableInClassList("busy", busy);
            startButton?.SetEnabled(!busy);
        }

        // ---- Settings ----

        /// <summary>Settings: every change applies at once through <paramref name="changed"/>, which also saves it.</summary>
        public void ShowSettings(GameSettings current, DisplayInfo display, Action<GameSettings> changed, Action back)
        {
            var s = current.Clone();
            var card = Page("settings", back);
            card.Add(Heading("SETTINGS"));
            void Changed() => changed(s.Clone());

            card.Add(Section2("DISPLAY"));
            if (display.InEditor)
            {
                var n = new Label("In the editor the Game view decides the size and the window: choose Free Aspect and Scale 1x in its menus. Display mode and resolution apply in a built game.");
                n.AddToClassList("why-no"); card.Add(n);
            }
            var modeRow = Steps("Mode", new[] { "Windowed", "Borderless", "Fullscreen" }, (int)s.Display, i => { s.Display = (DisplayMode)i; Changed(); });
            modeRow.SetEnabled(!display.InEditor); card.Add(modeRow);
            var sizes = display.Resolutions.Count > 0 ? display.Resolutions : new List<Vector2Int> { display.Native };
            int idx = Math.Max(0, sizes.FindIndex(r => r.x == s.Width && r.y == s.Height));
            if (s.Width == 0) idx = Math.Max(0, sizes.FindIndex(r => r == display.Native));
            var resRow = Stepper("Resolution", sizes.Select(r => $"{r.x} × {r.y}" + (r == display.Native ? "  (display)" : "")).ToList(), idx,
                i => { s.Width = sizes[i].x; s.Height = sizes[i].y; Changed(); });
            resRow.SetEnabled(!display.InEditor); card.Add(resRow);
            var scales = GameSettings.UiScaleSteps;
            card.Add(Steps("UI scale", scales.Select(x => x == 0 ? $"Auto ({Mathf.RoundToInt(display.AutoScale * 100)}%)" : $"{Mathf.RoundToInt(x * 100)}%").ToArray(),
                Array.IndexOf(scales, s.UiScale), i => { s.UiScale = scales[i]; Changed(); }));

            card.Add(Section2("PERFORMANCE"));
            card.Add(Steps("VSync", new[] { "Off", "On" }, s.VSync ? 1 : 0, i => { s.VSync = i == 1; Changed(); }));
            var caps = GameSettings.FrameCaps;
            card.Add(Steps("Frame cap", caps.Select(c => c == 0 ? "None" : c.ToString()).ToArray(), Array.IndexOf(caps, s.FrameCap), i => { s.FrameCap = caps[i]; Changed(); }));

            card.Add(Section2("GAME"));
            var speeds = GameSettings.Speeds;
            card.Add(Steps("Playback speed", speeds.Select(x => $"{x:0}×").ToArray(), Array.IndexOf(speeds, s.PlaybackSpeed), i => { s.PlaybackSpeed = speeds[i]; Changed(); }));
            card.Add(Steps("Edge scrolling", new[] { "Off", "On" }, s.EdgeScroll ? 1 : 0, i => { s.EdgeScroll = i == 1; Changed(); }));
            // The storyteller's event windows: the chronicle has every event under every choice.
            var ew = Steps("Event windows", new[] { "All", "Mine only", "Off" }, (int)s.EventWindows, i => { s.EventWindows = (EventWindows)i; Changed(); });
            ew.tooltip = "All: every storyteller event opens a window in the middle of the screen. Mine only: those striking your realm. Off: the chronicle and the map's bubble only.";
            card.Add(ew);
            var trim = Steps("Court prompts", new[] { "Full", "Trimmed" }, s.TrimCourtPrompts ? 1 : 0, i => { s.TrimCourtPrompts = i == 1; Changed(); });
            trim.tooltip = "Trimmed: a model court's prompt is kept under 1,600 tokens, dropping targets no order can take and then its oldest memories. Full: it reads every line. Applies to the next new game.";
            card.Add(trim);

            // Where portraits, banners and event pictures are painted (DR-025, DR-028): Local is the image model
            // inside the game, so nothing but this machine is needed; the rulers' model stays on its server.
            card.Add(Section2("PAINTED ART", "each world's portraits and banners, and a picture for each event"));
            var artNote = new Label(); artNote.AddToClassList("src"); artNote.style.whiteSpace = WhiteSpace.Normal; artNote.name = "art-note";
            void ArtNote() => artNote.text = RulerArtServer.Describe(s.Art) + " Applies from the next new game; event pictures change at once.";
            var art = Steps("Painted art", new[] { "Server", "Local", "Off" }, (int)s.Art, i => { s.Art = (ArtBackend)i; ArtNote(); Changed(); });
            art.tooltip = "Server: the image server (COMFY_URL). Local: Z-Image Turbo inside the game, on this machine's card, through stable-diffusion.cpp. Off: the art pack's pictures only.";
            card.Add(art);
            card.Add(artNote);
            ArtNote();
            var eventArt = Steps("Event pictures", new[] { "Off", "On" }, s.EventPictures ? 1 : 0, i => { s.EventPictures = i == 1; Changed(); });
            eventArt.tooltip = "On: each event gets a picture painted for its own story, in the background; the card shows the art pack's picture until it arrives.";
            card.Add(eventArt);

            card.Add(Section2("SOUND", "the first sounds; more come with the next set"));
            card.Add(Volume("Master", s.MasterVolume, v => { s.MasterVolume = v; Changed(); }));
            card.Add(Volume("Music", s.MusicVolume, v => { s.MusicVolume = v; Changed(); }));
            card.Add(Volume("Effects", s.EffectsVolume, v => { s.EffectsVolume = v; Changed(); }));
            card.Add(Volume("Interface", s.InterfaceVolume, v => { s.InterfaceVolume = v; Changed(); }));
            card.Add(Volume("Voices", s.VoiceVolume, v => { s.VoiceVolume = v; Changed(); }));

            // The lead's decisions (painted-realm-direction.md): room for them here before they exist.
            card.Add(Section2("VOICES", "spoken lines, as the lead decided them"));
            card.Add(Coming("Rulers", "Off by default; a click on a phrase in the chronicle speaks it"));
            card.Add(Coming("Storyteller", "On by default: its stories, events and large events read aloud"));

            card.Add(SoundTest()); // every cue, to hear them in one place
            var src = new Label("Saved as you change them, in settings.json in the game's data folder."); src.AddToClassList("src"); card.Add(src);
            var backB = new Button(back) { text = "Back" }; backB.AddToClassList("menu-button"); backB.AddToClassList("quiet");
            var foot = Row(backB); foot.style.marginTop = 10; card.Add(foot);
            Ornament();
        }

        /// <summary>Scripted rulers are your rivals when you rule, and a game made at once and replayed when you watch.</summary>
        private static string ScriptedLabel(bool rule) => rule ? "Scripted rivals" : "Scripted, a replay";

        private static VisualElement Steps(string label, string[] options, int selected, Action<int> chose)
        {
            var row = new VisualElement(); row.AddToClassList("set-row");
            row.Add(new Label(label) { style = { width = 130 } });
            var group = new VisualElement(); group.AddToClassList("set-steps");
            var buttons = new List<Button>();
            for (int i = 0; i < options.Length; i++)
            {
                int k = i;
                var b = new Button { text = options[i] }; b.AddToClassList("order-move");
                b.clicked += () => { for (int j = 0; j < buttons.Count; j++) buttons[j].EnableInClassList("pick", j == k); chose(k); };
                b.EnableInClassList("pick", i == selected);
                buttons.Add(b); group.Add(b);
            }
            row.Add(group);
            return row;
        }

        private static VisualElement Stepper(string label, List<string> options, int selected, Action<int> chose)
        {
            var row = new VisualElement(); row.AddToClassList("set-row");
            row.Add(new Label(label) { style = { width = 130 } });
            int i = Mathf.Clamp(selected, 0, Math.Max(0, options.Count - 1));
            var value = new Label(options.Count > 0 ? options[i] : "—") { style = { minWidth = 190, unityTextAlign = TextAnchor.MiddleCenter } };
            var prev = new Button { text = "‹" }; prev.AddToClassList("tbtn");
            var next = new Button { text = "›" }; next.AddToClassList("tbtn");
            prev.clicked += () => { if (i > 0) { i--; value.text = options[i]; chose(i); } };
            next.clicked += () => { if (i < options.Count - 1) { i++; value.text = options[i]; chose(i); } };
            row.Add(prev); row.Add(value); row.Add(next);
            return row;
        }

        private static VisualElement Volume(string label, float value, Action<float> changed)
        {
            var row = new VisualElement(); row.AddToClassList("set-row");
            row.Add(new Label(label) { style = { width = 130 } });
            var slider = new Slider(0, 1) { value = value }; slider.AddToClassList("set-slider");
            var pct = new Label($"{Mathf.RoundToInt(value * 100)}%") { style = { width = 44, unityTextAlign = TextAnchor.MiddleRight } };
            slider.RegisterValueChangedCallback(e => { pct.text = $"{Mathf.RoundToInt(e.newValue * 100)}%"; changed(e.newValue); });
            row.Add(slider); row.Add(pct);
            return row;
        }

        // ---- the display countdown ----

        private VisualElement confirm;

        /// <summary>After a display change: keep it, or it reverts by itself when the countdown ends.</summary>
        public void ShowDisplayConfirm(int seconds, Action keep, Action revert)
        {
            HideDisplayConfirm();
            confirm = new VisualElement(); confirm.AddToClassList("panel"); confirm.AddToClassList("offer");
            var head = new VisualElement(); head.AddToClassList("panel-head");
            var t = new Label("KEEP THIS DISPLAY?"); t.AddToClassList("panel-title"); head.Add(t);
            confirm.Add(head);
            var text = new Label(); text.AddToClassList("why-no"); text.style.marginLeft = 12; text.style.marginRight = 12; text.style.marginTop = 10;
            confirm.Add(text);
            var revertB = new Button(() => { HideDisplayConfirm(); revert(); }) { text = "Revert" }; revertB.AddToClassList("menu-button"); revertB.AddToClassList("quiet");
            var keepB = new Button(() => { HideDisplayConfirm(); keep(); }) { text = "Keep" }; keepB.AddToClassList("menu-button"); keepB.style.marginLeft = 8;
            var row = Row(new VisualElement { style = { flexGrow = 1 } }, revertB, keepB); row.style.paddingLeft = 12; row.style.paddingRight = 12; row.style.paddingBottom = 12;
            confirm.Add(row);
            Root.Add(confirm);
            int left = seconds;
            void Tick()
            {
                if (confirm == null) return;
                text.text = $"The display changed. It goes back to how it was in {left} s unless you keep it.";
                if (left-- <= 0) { HideDisplayConfirm(); revert(); return; }
                confirm.schedule.Execute(Tick).StartingIn(1000);
            }
            Tick();
        }

        public void HideDisplayConfirm() { confirm?.RemoveFromHierarchy(); confirm = null; }
        public bool DisplayConfirmOpen => confirm != null;

        // ---- the pause menu ----

        private Action pauseHelp;

        /// <summary>Rule mode on the writs turn: the pause menu offers the first-turn help, through this.</summary>
        public void ShowPauseHelp(Action open) => pauseHelp = open;

        /// <summary>
        /// The pause menu. With <paramref name="underWay"/> set (what would be lost, in a sentence), leaving for the
        /// start menu or quitting asks first.
        /// </summary>
        public void ShowPause(Action resume, Action settings, Action mainMenu, string note = null, Func<bool> advisorOn = null, Action<bool> setAdvisor = null,
            Action quit = null, string underWay = null)
        {
            void Again() => ShowPause(resume, settings, mainMenu, note, advisorOn, setAdvisor, quit, underWay);
            Action Asked(string title, string yes, Action go) => underWay == null ? go
                : () => ShowConfirm(title, underWay, yes, "Stay in the game", go, Again);
            var card = Page("pause", resume);
            card.Add(Heading("PAUSED"));
            card.Add(BigButton("Resume", "Esc", resume));
            if (pauseHelp != null) card.Add(BigButton("How to play", "Writs, armies, the stripes and markers on the map, your advisor", pauseHelp));
            if (advisorOn != null && setAdvisor != null)
            {
                bool on = advisorOn();
                card.Add(BigButton(on ? "Advisor: on" : "Advisor: off",
                    on ? "A model on your seat proposes each turn's orders. Click: plan alone from the next turn" : "Click: a model on your seat proposes each turn's orders, from the next turn",
                    () => { setAdvisor(!on); Again(); }));
            }
            card.Add(BigButton("Settings", null, settings));
            card.Add(BigButton("Back to the start menu", "Ends this game; a live or rule game lets the RTX 5080 go", Asked("LEAVE THIS GAME?", "Leave for the start menu", mainMenu)));
            if (quit != null) card.Add(BigButton("Quit", null, Asked("QUIT THE GAME?", "Quit", quit)));
            if (note != null) { var n = new Label(note); n.AddToClassList("src"); n.style.alignSelf = Align.Center; card.Add(n); }
            Ornament();
            TakeMenuItems(card, "menu-big");
            MenuMove(0);
        }

        // ---- the notice line ----

        /// <summary>A line across the top of the map: what went wrong, or what is happening.</summary>
        public void ShowNotice(string text)
        {
            if (notice == null)
            {
                notice = new VisualElement(); notice.AddToClassList("notice");
                noticeText = new Label(); notice.Add(noticeText);
                var close = new Button(() => notice.style.display = DisplayStyle.None) { text = "×" }; close.AddToClassList("tbtn"); notice.Add(close);
                Root.Add(notice);
            }
            noticeText.text = text;
            notice.style.display = string.IsNullOrEmpty(text) ? DisplayStyle.None : DisplayStyle.Flex;
        }

        // ---- drawn by code ----

        /// <summary>A thin gilt rule with a diamond at its centre, between a menu's parts.</summary>
        private sealed class GiltRule : VisualElement
        {
            public GiltRule()
            {
                style.height = 14; style.marginTop = 6; style.marginBottom = 6;
                generateVisualContent += ctx =>
                {
                    var r = contentRect; float y = r.height / 2, cx = r.width / 2;
                    var p = ctx.painter2D;
                    p.strokeColor = new Color32(201, 164, 90, 160); p.lineWidth = 1;
                    p.BeginPath(); p.MoveTo(new Vector2(r.width * 0.08f, y)); p.LineTo(new Vector2(cx - 10, y)); p.Stroke();
                    p.BeginPath(); p.MoveTo(new Vector2(cx + 10, y)); p.LineTo(new Vector2(r.width * 0.92f, y)); p.Stroke();
                    p.fillColor = new Color32(210, 173, 98, 255);
                    p.BeginPath(); p.MoveTo(new Vector2(cx, y - 5)); p.LineTo(new Vector2(cx + 5, y)); p.LineTo(new Vector2(cx, y + 5)); p.LineTo(new Vector2(cx - 5, y)); p.ClosePath(); p.Fill();
                };
            }
        }

        /// <summary>A sea-chart compass rose: rings, eight points in gilt and shadow, and the north mark.</summary>
        private sealed class CompassRose : VisualElement
        {
            public CompassRose()
            {
                pickingMode = PickingMode.Ignore;
                generateVisualContent += Draw;
            }

            private void Draw(MeshGenerationContext ctx)
            {
                var r = contentRect;
                var c = r.center; float R = Mathf.Min(r.width, r.height) / 2 - 2;
                var p = ctx.painter2D;
                Color gold = new Color32(210, 173, 98, 255), pale = new Color32(243, 226, 184, 255), dark = new Color32(60, 46, 28, 255);
                p.strokeColor = gold; p.lineWidth = 1.2f;
                p.BeginPath(); p.Arc(c, R * 0.92f, Angle.Degrees(0), Angle.Degrees(360)); p.Stroke();
                p.lineWidth = 0.8f;
                p.BeginPath(); p.Arc(c, R * 0.8f, Angle.Degrees(0), Angle.Degrees(360)); p.Stroke();
                for (int i = 0; i < 32; i++)
                {
                    float a = i * Mathf.PI * 2 / 32, len = i % 4 == 0 ? 0.12f : 0.06f;
                    var d = new Vector2(Mathf.Sin(a), -Mathf.Cos(a));
                    p.BeginPath(); p.MoveTo(c + d * R * 0.8f); p.LineTo(c + d * R * (0.8f + len)); p.Stroke();
                }
                // Eight points: the four winds long, the four between short; each half lit, half in shadow.
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI / 4;
                    float len = i % 2 == 0 ? R * 0.95f : R * 0.55f, w = i % 2 == 0 ? R * 0.16f : R * 0.12f;
                    var d = new Vector2(Mathf.Sin(a), -Mathf.Cos(a)); var n = new Vector2(-d.y, d.x);
                    p.fillColor = i % 2 == 0 ? gold : pale;
                    p.BeginPath(); p.MoveTo(c); p.LineTo(c + d * len); p.LineTo(c + n * w); p.ClosePath(); p.Fill();
                    p.fillColor = dark;
                    p.BeginPath(); p.MoveTo(c); p.LineTo(c + d * len); p.LineTo(c - n * w); p.ClosePath(); p.Fill();
                }
                p.fillColor = gold;
                p.BeginPath(); p.Arc(c, R * 0.07f, Angle.Degrees(0), Angle.Degrees(360)); p.Fill();
                // The north mark: a small fleur above the ring.
                var top = c + new Vector2(0, -R);
                p.BeginPath(); p.MoveTo(top + new Vector2(0, -2)); p.LineTo(top + new Vector2(4, 4)); p.LineTo(top + new Vector2(-4, 4)); p.ClosePath(); p.Fill();
            }
        }
    }
}
