using System;
using System.Collections.Generic;
using Il2Cpp;
using MelonLoader;
using UnityEngine;

[assembly: MelonInfo(typeof(WorkingVehicles.Mod), "Working Vehicles", "1.9.1", "stykko")]
[assembly: MelonGame("Hinterland", "TheLongDark")]

namespace WorkingVehicles
{
    /// <summary>What the mod knows about each vehicle in the world.</summary>
    internal class Veh
    {
        public Transform root;
        public string shownName;          // Mod.NameOf
        public bool shownEn;
        public Vector3 orig;
        public bool isRunning;
        public float steering;            // degrees, positive = to the right
        public Body body;
        public bool bodyTried;
        public float level = 1f;         // snow: 0 = clean, 1 = all
        public float hour = -1f;         // in-game hours of the last snow update
        public float levelSaved = 1f;
        public bool isTruck;         // the trucks (and cars) need a battery: "motorized vehicle"
        public bool isCar;           // car (uses the car settings); isTruck is also true for cars
        public bool isBus;           // the Blackrock prison bus (isTruck is also true): heavy, slow, its own seat and hood (Bus.cs)
        public OwnCar own;           // which of the mod's own vehicles it is (isCar is also true): its engine, its own sizes. Null: a vehicle of the game
        /// <summary>Which engine it carries: its parts only fit that one.</summary>
        public int Engine { get { return isBus ? Parts.Diesel : own != null ? own.engineKind : Parts.Four; } }
        /// <summary>The snowmobile: skis, a track, nothing around the rider.</summary>
        public bool Sled { get { return own != null && own.sled; } }
        /// <summary>The trailer: no engine, no seats (isTruck is false). It is towed (Towing.cs).</summary>
        public bool Trailer { get { return own != null && own.trailer != null; } }
        public Veh tug, towed;           // the trailer: what pulls it; a vehicle: the trailer it pulls
        public TrailerBody trailerBody;  // the trailer: what moves on it
        public Tail tail;                // a vehicle: where it wears the ball of the hitch
        /// <summary>What its tank holds.</summary>
        public float Liters { get { return own != null ? own.tank : DataTank.Capacity; } }
        /// <summary>It has no battery to look for, install or charge: a cord starts it.</summary>
        public bool NoBattery { get { return own != null && own.noBattery; } }
        /// <summary>What takes its engine to the ground.</summary>
        public Gearbox.Kind Box { get { return isBus ? Gearbox.Kind.Bus : own != null ? (own.sled ? Gearbox.Kind.Belt : own.engineKind == Parts.Six ? Gearbox.Kind.Six : own.engineKind == Parts.Modern ? Gearbox.Kind.Modern : Gearbox.Kind.Eight) : isCar ? Gearbox.Kind.Car : Gearbox.Kind.Truck; } }
        /// <summary>It has a heater fed by the hot water of the engine instead of A/C: the same switch, the same warmth.</summary>
        public bool Heater { get { return own != null && own.heater; } }
        /// <summary>There is current for the lights and the dashboard: from the battery; without one, from the magneto while the engine turns.</summary>
        public bool Power { get { return NoBattery ? isRunning && !WithoutFuel : (battery && batteryCondition > Parts.Min) || !Settings.RequireBattery(); } }
        /// <summary>Its panel in Mod Options.</summary>
        public VehKind Kind { get { return own != null ? own.kind : isBus ? VehKind.Bus : isCar ? VehKind.Car : VehKind.Truck; } }
        public bool battery;
        public float batteryCondition = 1f;
        public Hood hood;
        public bool hoodTried;
        public Dashboard dashboard;          // dashboard gauges, buttons and lights (trucks)
        public bool dashboardTried;
        public float dashboardT;
        public float[] parts;           // condition of each engine part; -1 = not there
        public float fuel = 0.4f; // tank: 0..1 (60 L)
        public Tank tank;            // fuel cap (trucks)
        public bool tankTried;
        public bool noticeLow;
        public string gid;            // garage id: this vehicle was brought out of the garage (it is not a vehicle of the game)
        public Transform keyRoot, keyTurn;   // ignition key (Key.cs): the lock and the part that turns
        public float keyAngle;
        public bool keyTried;

        /// <summary>Why the truck cannot run (null = it can).</summary>
        public string Reason()
        {
            if (isTruck && Settings.AuroraOnly() && !AuroraGate.Active()) return L.T("sin aurora no hay energía", "no power without an aurora");
            if (!isTruck || !Settings.RequireBattery()) return null;
            if (!NoBattery)
            {
                if (!battery) return L.T("falta la batería", "the battery is missing");
                if (batteryCondition <= Parts.Min) return L.T("la batería está descargada (", "the battery is dead (") + Parts.Pct(batteryCondition) + ")";
                if (Bolts.AnyLoose(this, Hood.BatteryPart)) return L.T("los bornes de la batería están flojos", "the battery terminals are loose");
            }
            if (parts == null) return null;
            for (int i = 0; i < Parts.CountFor(isBus) && i < parts.Length; i++)     // the bus-only slots (turbo, glow plugs) do not count for the others
            {
                if (Parts.Optional(i, Engine)) continue;
                if (parts[i] < 0f) return L.T("falta: ", "missing: ") + Parts.NameFor(i, Engine);
                if (Bolts.AnyLoose(this, i)) return Parts.NameFor(i, Engine) + L.T(" sin ajustar", " is not tightened");
                if (parts[i] <= Parts.Min) return Parts.NameFor(i, Engine) + L.T(" muy dañada (", " is too damaged (") + Parts.Pct(parts[i]) + ")";
            }
            return null;
        }

        /// <summary>Some part, needed or not, is not in its place.</summary>
        public bool SomeMissing
        {
            get
            {
                if (!NoBattery && !battery) return true;
                for (int i = 0; parts != null && i < Parts.CountFor(isBus) && i < parts.Length; i++) if (parts[i] < 0f) return true;
                return false;
            }
        }

        /// <summary>An optional part (belt, compressor) that is in place, tight and still works.</summary>
        public bool Works(int i)
        {
            return parts != null && i < parts.Length && parts[i] > Parts.Min && !Bolts.AnyLoose(this, i);
        }

        /// <summary>The alternator charges the battery only through the accessory belt.</summary>
        public bool Charging { get { return Works(Parts.Alternator) && Works(Parts.AccBelt); } }

        /// <summary>The A/C needs its compressor and the belt that turns it (the heater of the old pickup, the water pump in the same place).</summary>
        public bool AcWorks { get { return Works(Parts.AcCompressor) && Works(Parts.AccBelt); } }

        /// <summary>What an optional part that is missing or broken leaves without working (for the engine screens).</summary>
        public string OptionalProblem()
        {
            if (parts == null) return null;
            if (Engine == Parts.Stroke)
            {
                if (!Works(Parts.TimingBelt)) return L.T("sin correa de transmisión: el motor anda, pero la moto no avanza", "no drive belt: the engine runs, but the snowmobile doesn't move");
                if (!Works(Parts.Fan) || !Works(Parts.Cap)) return L.T("sin turbina o campana de aire: el motor se recalienta y pierde fuerza", "no cooling fan or shroud: the engine overheats and loses power");
                if (!Works(Parts.AccBelt)) return L.T("sin escape: el motor pierde fuerza", "no exhaust: the engine loses power");
                return null;
            }
            if (!Works(Parts.AccBelt)) return Heater ? L.T("sin correa de accesorios: no carga la batería ni anda la calefacción", "no accessory belt: the battery doesn't charge and the heater doesn't work")
                                                     : L.T("sin correa de accesorios: no carga la batería ni anda el A/C", "no accessory belt: the battery doesn't charge and the A/C doesn't work");
            if (Heater && !Works(Parts.AcCompressor)) return L.T("sin bomba de agua: la calefacción no funciona", "no water pump: the heater doesn't work");
            if (!Works(Parts.AcCompressor)) return L.T("sin compresor: el A/C no funciona", "no compressor: the A/C doesn't work");
            if (isBus && !Works(Parts.Turbo)) return L.T("turbo roto o ausente: el bus anda, pero con menos fuerza", "turbo broken or missing: the bus runs, but with less power");
            return null;
        }

        /// <summary>The engine turns the wheels (or the track): without its drive belt the snowmobile stays where it is.</summary>
        public bool Drives { get { return Engine != Parts.Stroke || Works(Parts.TimingBelt); } }

        /// <summary>How much of its pull the engine has left without the parts it can run without (the bus's turbo has its own way: Bus.cs).</summary>
        public float Strength { get { return Engine != Parts.Stroke ? 1f : (Works(Parts.AccBelt) ? 1f : 0.75f) * (Works(Parts.Fan) && Works(Parts.Cap) ? 1f : 0.70f); } }

        public bool Broken { get { return Reason() != null; } }

        /// <summary>Empty tank (trucks only, if consumption is on).</summary>
        public bool WithoutFuel { get { return isTruck && Settings.UseFuel() && fuel <= 0.001f; } }

        /// <summary>How many parts (counting the battery) are below 50 %.</summary>
        public int WornOnes()
        {
            int n = battery && batteryCondition < Parts.Worn ? 1 : 0;
            if (parts != null)
                for (int i = 0; i < Parts.Count; i++)
                    if (parts[i] >= 0f && parts[i] < Parts.Worn) n++;
            return n;
        }
    }

    /// <summary>
    /// Moves the ORIGINAL truck while the player is seated (PlayerInVehicle.IsInside()).
    /// It doesn't touch getting in/out or the camera: the game already leaves the player at the door's "CameraDummy";
    /// the mod only moves the truck and drags the player and their view along with it.
    /// </summary>
    public partial class Mod : MelonMod
    {
        // Game references (requested again when sitting down)
        PlayerInVehicle inVeh;
        vp_FPSCamera vpCam;
        vp_FPSController ctrl;
        Transform root, dummyCam, playerRoot;
        Vector3 fwdLocal;

        bool driving;
        float vel;
        Vector3 normalSmooth = Vector3.up;
        float velV, withoutGroundT, goodT;                 // vertical speed (gravity), time without ground found, timer for the safe spot
        Vector3 lastGood;                           // last position where the truck stood on the ground
        Quaternion lastRotGood;
        bool hasGood;
        float logT;
        bool errorLogged;
        Veh current;

        // Persistence and dragged objects
        readonly HashSet<int> seen = new HashSet<int>();
        readonly Dictionary<int, Veh> vehs = new Dictionary<int, Veh>();
        float scanningT, saveT;
        readonly Engine engine = new Engine();
        readonly Gearbox gearbox = new Gearbox();
        readonly List<Transform> carried = new List<Transform>();
        readonly List<Rigidbody> bodiesFixed = new List<Rigidbody>();

        // Vehicle menu
        bool menuOpen;
        int sel;
        static string NameOption(int i)
        {
            switch (i)
            {
                case 0: return L.T("Motor", "Engine");
                case 1: return L.T("Nieve", "Snow");
                case 2: return L.T("Luces", "Lights");
                case 3: return L.T("Aire acondicionado", "Air conditioning");
                case 4: return L.T("Combustible", "Fuel");
                case 5: return L.T("Luz de techo", "Dome light");
                default: return L.T("Cerrar", "Close");
            }
        }

        static readonly string[] options = { "Motor", "Nieve", "Luces", "Aire acondicionado", "Combustible", "Luz de techo", "Cerrar" };
        string notice = "";
        float noticeT;

        // the developer's test bench (tools\DevTest, only with -p:DevTest=true): in a normal build these calls do not exist
        partial void DevStart();
        partial void DevUpdate();
        partial void DevGui();
        partial void DevScene(string name);

        public override void OnInitializeMelon()
        {
            ModRef.Instance = this;
            DevStart();
            Cfg.Init();
            // translations of the Mod Options texts: the patches must be in place before the options page is registered
            try { HarmonyInstance.CreateClassProcessor(typeof(LocalizationPatch)).Patch(); } catch (Exception e) { LoggerInstance.Warning("Localization patch (game strings): " + e.Message); }
            try { HarmonyInstance.CreateClassProcessor(typeof(DescriptionTextTranslatePatch)).Patch(); } catch (Exception e) { LoggerInstance.Warning("Localization patch (descriptions): " + e.Message); }
            Settings.Start();
            try { Radio.Scan(); } catch (Exception) { }           // creates the music folder (Mods\WorkingVehicles) so it is easy to find
            try { Patches.Apply(HarmonyInstance); } catch (Exception e) { LoggerInstance.Warning("Could not apply the inventory patches: " + e.Message); }
            try { CamperKitPatches.Apply(HarmonyInstance); } catch (Exception e) { LoggerInstance.Warning("Could not apply the motorhome patches: " + e.Message); }
            LoggerInstance.Msg("Working Vehicles " + Info.Version + " loaded. Keys (change them in Mod Options): " + Settings.KeyGarage() + " = garage, " + Settings.KeyMenu() + " = vehicle menu. Sit in a truck or car and use W A S D / Space.");
        }

        public override void OnUpdate()
        {
            DevUpdate();
            Settings.Tick();
            try
            {
                if (noticeT > 0f) noticeT -= Time.unscaledDeltaTime;
                ModRef.RunLater();
                SoundTick();
                if (Cfg.Enabled.Value)
                {
                    CamperEarly();                 // also while paused: a game saved inside the motorhome needs its room right away
                    CamperKit.Tick();
                }

                if (!Cfg.Enabled.Value || Time.timeScale < 0.01f || Persistence.InMenu)
                {
                    menuOpen = false;
                    hoodMenu = false;
                    confirmStore = false;
                    garageMenu = false;
                    trailerMenu = false;
                    if (driving && !Cfg.Enabled.Value) Stop("mod desactivado");
                    return;
                }

                if (Keys.Taken)                    // a screen of the game was opened (backpack, map...): ours close
                {
                    menuOpen = hoodMenu = confirmStore = garageMenu = trailerMenu = false;
                    if (Radio.menu) Radio.Close();
                }

                if (!driving)
                {
                    scanningT -= Time.unscaledDeltaTime;
                    if (scanningT <= 0f) { scanningT = ScanInterval(); RestoreVehicles(); }
                }

                FovTick(false);
                ProcessJob();
                UpdateSnow(Time.unscaledDeltaTime);

                VehicleDoor door;
                bool seated = IsSeated(out door);
                playerInVehicle = seated || driving;

                // Only the trucks are driven (the other vehicles have no engine, battery or fuel); there is an experimental option for the rest.
                if (seated && !driving && job == null && !Settings.DriveOther())
                {
                    Transform rv = RootOf(door);
                    if (rv == null || !IsTruckRoot(rv)) seated = false;
                }

                if (seated && !driving && job == null && !CamperBusy)
                {
                    // Seated suddenly shortly after loading the game (without having seen the entry): that was the game, not you.
                    bool forced = Cfg.ExitOnLoad.Value && Time.realtimeSinceStartup - lastLoad < 25f && Time.realtimeSinceStartup - enteringT > 3f;
                    if (forced) StartExit(door);
                    else Begin(door);
                }
                else if (!seated && driving) Stop("the player left or is in transition");

                OwnTick(Time.unscaledDeltaTime);
                TrailerTick(Time.unscaledDeltaTime);
                TickRadio();
                TickIdle(Time.deltaTime);
                Probe.Tick();

                if (driving)
                {
                    if (current.isRunning && Settings.AuroraOnly() && !AuroraGate.Active())
                    {
                        current.isRunning = false;
                        engine.ShutDown();
                        Notice(L.T("Terminó la aurora: el motor se apaga", "The aurora ended: the engine shuts off"));
                        SavePosition();
                    }
                    if (autoStartT > 0f && (autoStartT -= Mathf.Min(Time.deltaTime, 0.05f)) <= 0f && !current.isRunning) ToggleEngine();      // the option: on by itself
                    UpdateStarter(Mathf.Min(Time.deltaTime, 0.05f));
                    TickKey(Mathf.Min(Time.deltaTime, 0.05f));
                    if (!current.isRunning && startsT <= 0f) offT += Time.unscaledDeltaTime; else offT = 0f;
                    ControlAc(Mathf.Min(Time.deltaTime, 0.05f));
                    HandleMenu();
                    Drive(Mathf.Min(Time.deltaTime, 0.05f));
                    HandleDashboard(Mathf.Min(Time.deltaTime, 0.05f));
                }
                else
                {
                    menuOpen = false;
                    if (Keys.Down(Settings.KeyGenerate())) GenerateParts();
                    UpdateProps(Time.unscaledDeltaTime);
                    GarageTick(Time.unscaledDeltaTime);
                    if (inspecting) { UpdateInspect(seated); return; }
                    bool atTrailer = TrailerMenu(seated);
                    if (atTrailer) hint = "";
                    else
                    {
                        HandleHood(seated);
                        HandleFuel(seated);
                        HandleSnowOutside(seated);
                    }
                    CamperTick(Time.unscaledDeltaTime, seated);
                    BusTick(Time.unscaledDeltaTime, seated);
                    if (!atTrailer) TrailerLook(seated);
                }
            }
            catch (Exception e)
            {
                if (driving) { driving = false; vel = 0f; menuOpen = false; DropObjects(); engine.TurnOff(); }
                if (!errorLogged)
                {
                    errorLogged = true;
                    LoggerInstance.Error("Error in Working Vehicles (shown only once): " + e);
                }
            }
        }

        // ------------------------------------------------------------------ vehicle menu

        void Notice(string t) { notice = t; noticeT = 2.5f; }

        void HandleMenu()
        {
            if (Radio.menu) return;                                     // the radio's menu has the keys
            if (!menuOpen && !Ctrl() && Keys.Down(Settings.KeyDome()) && current.dashboard != null && !current.dashboard.inAdjust)
                Notice(current.dashboard.ToggleDome(HasPower(current)));
            if (Keys.Down(Settings.KeyMenu()))
            {
                menuOpen = !menuOpen;
                sel = 0;
                return;
            }
            if (!menuOpen) return;

            if (Keys.Down(KeyCode.Backspace)) { menuOpen = false; return; }
            if (Keys.Down(KeyCode.DownArrow)) sel = (sel + 1) % options.Length;
            if (Keys.Down(KeyCode.UpArrow)) sel = (sel + options.Length - 1) % options.Length;
            if (Keys.Down(KeyCode.Return) || Keys.Down(KeyCode.KeypadEnter))
            {
                if (sel == 0) ToggleEngine();
                else if (sel == 1) ToggleSnow();
                else if (sel == 2) Notice(current.dashboard != null ? current.dashboard.ToggleLights(!HasPower(current)) : L.T("El tablero todavía no está listo", "The dashboard isn't ready yet"));
                else if (sel == 3) Notice(current.dashboard != null ? current.dashboard.ToggleAc(!HasPower(current)) : L.T("El tablero todavía no está listo", "The dashboard isn't ready yet"));
                else if (sel == 5) Notice(current.dashboard != null ? current.dashboard.ToggleDome(HasPower(current)) : L.T("El tablero todavía no está listo", "The dashboard isn't ready yet"));
                else if (sel == 6) menuOpen = false;
                else Notice(L.T("Combustible: ", "Fuel: ") + Mathf.RoundToInt(current.fuel * current.Liters) + L.T(" L de ", " L of ") + Mathf.RoundToInt(current.Liters) + L.T(". Se carga en las bombas de las gasolineras (abrí el tapón del tanque).", ". Fill up at the gas station pumps (open the fuel cap first)."));
            }
        }

        // ------------------------------------------------------------------ engine part wear (by distance traveled)

        void WearParts(float dt, bool on)
        {
            if (!on || current == null || !current.isTruck || current.parts == null) return;
            float per10 = Settings.WearPer10Km();
            if (per10 <= 0f) return;
            float meters = Mathf.Abs(vel) * dt;
            if (meters <= 0f) return;
            float loss = per10 / 100f * meters / 10000f;           // fraction of condition per meter
            for (int i = 0; i < Parts.Count && i < current.parts.Length; i++)
            {
                float c = current.parts[i];
                if (c < 0f) continue;                                  // part that is not installed
                if (i == Parts.TimingCover) continue;                  // a cover does not wear by driving
                float n = Mathf.Max(Parts.Floor, c - loss);
                current.parts[i] = n;
                if (c >= Parts.Worn && n < Parts.Worn)
                    Notice(Parts.NameFor(i, current.Engine) + L.T(" está gastada (" , " is worn (") + Parts.Pct(n) + ")");
                if (c > Parts.Min && n <= Parts.Min && Parts.Optional(i, current.Engine))
                    Notice(Parts.NameFor(i, current.Engine) + L.T(" se rompió", " broke"));
                else if (c > Parts.Min && n <= Parts.Min)
                {
                    Notice(Parts.NameFor(i, current.Engine) + L.T(" se rompió: el motor se detiene", " broke: the engine stops"));
                    if (current.isRunning) { current.isRunning = false; engine.ShutDown(); }
                    SavePosition();
                }
            }
        }

        // ------------------------------------------------------------------ battery: drains only when starting and with lights / A/C on while the engine is OFF; recharges while the engine runs

        // The radio left on keeps playing from the vehicle when you get out (quieter and muffled), using the battery.
        Veh radioVeh;

        void TickRadio()
        {
            if (current != null)
            {
                if (radioVeh != current && Radio.on) Radio.TurnOff();      // you sat in another vehicle: the old one's radio goes off
                radioVeh = current;
            }
            bool inside = driving && current != null;
            if (inside)
            {
                Radio.Tick(true, current.isTruck && (current.isRunning ? !current.Broken && !current.WithoutFuel : current.Power), current.root);
                return;
            }
            Veh v = radioVeh;
            bool ok = v != null && v.root != null && v.root.gameObject.activeInHierarchy && v.Power;
            if (ok)
            {
                Transform pl = GameManager.GetPlayerTransform();
                ok = pl != null && (pl.position - v.root.position).sqrMagnitude < 150f * 150f;      // far away it is switched off (and stops using the battery)
            }
            if (Radio.on && ok)
            {
                v.batteryCondition = Mathf.Clamp01(v.batteryCondition - Settings.BatteryDrain() / 5f / 100f * Time.deltaTime);
                if (v.batteryCondition <= Parts.Min) ok = false;
            }
            if (Radio.on && !ok) { Radio.TurnOff(); try { if (v != null && v.root != null) SaveVeh(v); } catch (Exception) { } }
            Radio.Tick(false, ok && Radio.on, ok ? v.root : null);
        }

        /// <summary>The vehicle has a battery with charge (the dome light needs it).</summary>
        static bool HasPower(Veh v) { return v != null && v.Power; }

        void DrainBattery(float dt)
        {
            if (current != null && current.dashboard != null) current.dashboard.DomePower(HasPower(current));
            if (current == null || !current.isTruck || !current.battery || !Settings.RequireBattery()) return;
            bool ac = current.dashboard != null && current.dashboard.ac;
            bool lights = current.dashboard != null && current.dashboard.lights;
            bool running = current.isRunning && !current.WithoutFuel;
            float change = 0f;
            if (startsT > 0f) change -= Settings.BatteryDrain() / 5f * 3f;             // starting the engine costs battery
            else if (!running && (ac || lights || Radio.on)) change -= Settings.BatteryDrain() / 5f;   // lights / A/C / radio with the engine OFF drain it
            else if (!running && current.dashboard != null && current.dashboard.dome) change -= Settings.BatteryDrain() / 5f * 0.05f;   // the dome light alone: very little
            else if (running && current.Charging) change += Settings.BatteryRecharge() / 10f;     // engine running: the alternator recharges it
            else if (running) change -= Settings.BatteryDrain() / 5f * ((ac && current.AcWorks) || lights || Radio.on ? 1f : 0.35f);   // no belt / alternator: the ignition lives off the battery
            if (change == 0f) return;
            float before = current.batteryCondition;
            current.batteryCondition = Mathf.Clamp01(current.batteryCondition + change / 100f * dt);
            if (before > Parts.Min && current.batteryCondition <= Parts.Min)
            {
                // ran out of battery: the engine turns off (and the dashboard turns off lights and A/C by itself)
                if (current.isRunning) { current.isRunning = false; engine.ShutDown(); }
                if (current.dashboard != null) current.dashboard.DomePower(false);
                SavePosition();
                Notice(L.T("Batería agotada", "Battery dead"));
            }
        }

        // ------------------------------------------------------------------ air conditioning (heats the cabin)

        float tempBase = float.NaN;        // temperature increase the game gives for being inside the vehicle (the original)
        float acExtra;                   // degrees the air conditioning adds on top of the original
        float acT0 = float.NaN;          // interior temperature without A/C (so we never overshoot)
        float acLog;
        bool acDeadTold;

        void ControlAc(float dt)
        {
            try
            {
                PlayerInVehicle pv = GameManager.GetPlayerInVehicle();
                Weather w = GameManager.GetWeatherComponent();
                if (pv == null || w == null || current == null) return;
                if (float.IsNaN(tempBase)) tempBase = pv.m_TempIncrease;
                if (current.Sled) { RideOutside(pv, w); return; }

                bool asked = current.dashboard != null && current.dashboard.ac && current.isRunning && !current.Broken && !current.WithoutFuel;
                bool active = asked && current.AcWorks;
                if (asked && !active && !acDeadTold)
                {
                    acDeadTold = true;
                    Notice((current.Heater ? L.T("La calefacción no funciona: ", "The heater doesn't work: ") : L.T("El A/C no funciona: ", "The A/C doesn't work: "))
                        + (!current.Works(Parts.AccBelt) ? L.T("falta la correa de accesorios", "the accessory belt is missing") : current.Heater ? L.T("revisá la bomba de agua", "check the water pump") : L.T("revisá el compresor", "check the compressor")));
                }
                if (!asked) acDeadTold = false;
                float target = Settings.TempAc();
                float temp = w.GetCurrentTemperature();
                if (acExtra <= 0.001f && !active) acT0 = temp;               // "normal" cabin temperature
                if (active && float.IsNaN(acT0)) acT0 = temp - acExtra;

                float before = acExtra;
                if (active)
                {
                    if (temp < target - 0.2f) acExtra += 0.12f * dt;        // rises gradually (~2 °C every 17 seconds)
                    else if (temp > target + 0.5f) acExtra -= 0.12f * dt;
                    float limit = Mathf.Max(0f, target - acT0 + 2f);       // never more than needed to reach the target
                    acExtra = Mathf.Clamp(acExtra, 0f, limit);
                }
                else acExtra = Mathf.Max(0f, acExtra - 0.08f * dt);       // without A/C it gradually cools down

                if (Mathf.Abs(acExtra - before) > 0f) pv.m_TempIncrease = tempBase + acExtra;

                if ((active || acExtra > 0.01f) && Time.unscaledTime > acLog)
                {
                    acLog = Time.unscaledTime + 15f;
                    LoggerInstance.Msg("[AC] cabin " + temp.ToString("F1") + " °C (target " + target.ToString("F0") + "), original increase +" + tempBase.ToString("F1") + ", A/C +" + acExtra.ToString("F1") + (active ? " (on)" : " (off)"));
                }
            }
            catch (Exception e)
            {
                if (!acError) { acError = true; LoggerInstance.Warning("[AC] could not control the temperature: " + e.Message); }
            }
        }
        bool acError;

        /// <summary>On the snowmobile there is nothing around the rider: none of the warmth the game gives for sitting in a vehicle.</summary>
        void RideOutside(PlayerInVehicle pv, Weather w)
        {
            if (pv.m_TempIncrease != 0f) pv.m_TempIncrease = 0f;
        }

        void RestoreAc()
        {
            try
            {
                acExtra = 0f;
                acT0 = float.NaN;
                if (float.IsNaN(tempBase)) return;
                PlayerInVehicle pv = GameManager.GetPlayerInVehicle();
                if (pv != null) pv.m_TempIncrease = tempBase;
            }
            catch (Exception) { }
        }

        // ------------------------------------------------------------------ hood, engine and battery

        Veh hoodVeh;
        /// <summary>The engine menu or Inspect engine is open: the player does not walk (the mouse still looks around).</summary>
        internal bool FreezeMove { get { return hoodMenu || inspecting; } }
        /// <summary>Saves what the garage vehicles hold right now (glovebox, trunk, state). Called through ModRef when the game saves.</summary>
        internal void SyncLiveNow() { try { SyncLive(); } catch (Exception) { } CamperSyncNow(); }

        /// <summary>A saved game was loaded: look again for a motorhome the player was inside of.</summary>
        internal void CamperReverted() { camperLegacyChecked = false; }

        bool hoodMenu;
        int selHood;
        bool playerInVehicle;
        // The battery and part rows only show their state (parts are taken off in "Inspect engine").
        // The "get parts / drop pack" row is a testing trick: only in debug mode.
        bool RowHidden(int i)
        {
            if (i == 0 && hoodVeh != null && hoodVeh.NoBattery) return true;
            if (i <= Parts.Count) return !Settings.EasyMode() || (i - 1 >= Parts.Turbo && (hoodVeh == null || !hoodVeh.isBus));   // easy mode: the parts are picked and taken off right here (the turbo: bus only)
            if (i == Parts.Count + 2) return !Settings.Debug();
            if (i == Parts.Count + 4) return hoodVeh == null || hoodVeh.level <= 0.02f;      // clean the snow: only if there is snow
            if (i == Parts.Count + 5) return !CamperAllowed(hoodVeh);                        // motorhome: trucks only, never cars
            return false;
        }

        /// <summary>Next visible row of the engine menu in that direction (+1 / -1).</summary>
        int NextHood(int from, int dir)
        {
            int n = optionsHood.Length, s = from;
            for (int k = 0; k < n; k++)
            {
                s = (s + dir + n) % n;
                if (!RowHidden(s)) return s;
            }
            return from;
        }
        string hint = "";
        // 0 = battery, 1..Parts.Count = engine parts (state only), then inspect, pack, garage, snow, motorhome and exit
        static readonly string[] optionsHood = HoodRows();
        static string[] HoodRows()
        {
            string[] tail = { "Inspeccionar motor", "Soltar la mochila en el suelo", "Guardar el vehículo en el garaje", "Limpiar la nieve", "Casa rodante", "Salir" };
            var a = new string[Parts.Count + 1 + tail.Length];
            a[0] = "Batería";
            for (int i = 1; i <= Parts.Count; i++) a[i] = "";
            for (int i = 0; i < tail.Length; i++) a[Parts.Count + 1 + i] = tail[i];
            return a;
        }
        const string NameBattery = "GEAR_CarBattery";

        public override void OnLateUpdate()
        {
            Blur.Update(Time.unscaledDeltaTime);
            FovTick(true);
            LateInspect();
            try { Trunk.Tick(Time.deltaTime); } catch (Exception) { }
            try
            {
                foreach (Veh v in vehs.Values)
                    if (v.hood != null)
                    {
                        if (v.hood.Stale && insVeh != v) RebuildHood(v);
                        if (v.hood == null) continue;
                        // the engine moves only with the player outside: while driving nobody sees it and it would cost frames
                        // only an engine that is really running out there (its idle is heard): with "start when sitting" every vehicle
                        // nobody had touched counted as running and its fan spun
                        v.hood.Animate = v.isRunning && idling.ContainsKey(v) && !playerInVehicle && !Settings.LowResources();   // low-resource mode: no animation
                        v.hood.Update();
                    }
            }
            catch (Exception) { }
        }

        static int BatteriesInInventory()
        {
            try
            {
                Inventory inv = GameManager.GetInventoryComponent();
                return inv != null ? inv.GetNumGearWithName(NameBattery) : 0;
            }
            catch (Exception) { return 0; }
        }

        bool TakeBattery(Veh v)
        {
            try
            {
                Inventory inv = GameManager.GetInventoryComponent();
                if (inv == null || inv.GetNumGearWithName(NameBattery) <= 0) return false;
                GearItem gi = inv.GetHighestConditionGearThatMatchesName(NameBattery);
                if (gi == null) return false;
                v.batteryCondition = Mathf.Clamp01(gi.GetNormalizedCondition());
                inv.RemoveGear(gi.gameObject);
                UnityEngine.Object.Destroy(gi.gameObject);
                return true;
            }
            catch (Exception e) { LoggerInstance.Warning("Could not take the battery out of the inventory: " + e.Message); return false; }
        }

        bool GiveBackBattery(Veh v)
        {
            try
            {
                PlayerManager pm = GameManager.GetPlayerManagerComponent();
                GearItem gi = GearItem.InstantiateGearItem(NameBattery);
                if (gi == null || pm == null) return false;
                try { gi.SetNormalizedHP(v.batteryCondition, false); } catch (Exception) { }
                pm.AddItemToPlayerInventory(gi, false, true);
                return true;
            }
            catch (Exception e) { LoggerInstance.Warning("Could not return the battery to the inventory: " + e.Message); return false; }
        }

        void ActionBattery(Veh v)
        {
            if (v.battery)
            {
                if (!GiveBackBattery(v)) { Notice(L.T("No pude devolverla al inventario", "Could not return it to the inventory")); return; }
                v.battery = false;
                v.isRunning = false;
                ApplyHood(v);
                Notice(L.T("Batería retirada", "Battery removed"));
            }
            else
            {
                if (!TakeBattery(v)) { Notice(L.T("No tenés una batería de auto en el inventario", "You don't have a car battery in your inventory")); return; }
                v.battery = true;
                ApplyHood(v);
                Notice(L.T("Batería instalada", "Battery installed"));
            }
            SaveVeh(v);
            LoggerInstance.Msg("Battery of '" + v.root.name + "': " + (v.battery ? "INSTALLED" : "removed"));
        }

        void ChangeOfParts(Veh v)
        {
            v.isRunning = false;
            ApplyHood(v);
            SaveVeh(v);
            Storage.Save(Persistence.Slot());
        }

        void ActionPart(Veh v, int i)
        {
            if (v.parts == null) return;
            if (v.parts[i] >= 0f)
            {
                // removing: whatever is mounted on top must be removed first
                List<int> blk = Parts.Blocking(i, v.parts, v.Engine);
                if (blk.Count > 0) { Notice(L.T("Primero sacá: ", "Remove first: ") + Parts.NameFor(blk[0], v.Engine)); return; }
                if (PartItems.Active)
                {
                    if (!PartItems.Give(Parts.TypeOf(i, v.Engine), v.parts[i])) { Notice(L.T("No pude pasarla al inventario", "Could not move it to the inventory")); return; }
                    Notice(Parts.NameFor(i, v.Engine) + L.T(" retirada (está en tu inventario)", " removed (it's in your inventory)"));
                }
                else
                {
                    Storage.pack.Add(new InPack { type = Parts.TypeOf(i, v.Engine), condition = v.parts[i] });
                    Notice(Parts.NameFor(i, v.Engine) + L.T(" retirada (está en tu mochila)", " removed (it's in your pack)"));
                }
                v.parts[i] = -1f;
            }
            else
            {
                int baseP = Parts.MissingBase(i, v.parts, v.Engine);
                if (baseP >= 0) { Notice(L.T("Primero instalá: ", "Install first: ") + Parts.NameFor(baseP, v.Engine)); return; }
                foreach (int o in Parts.OverOf(i, v.Engine)) if (v.parts[o] >= 0f) { Notice(L.T("Primero sacá: ", "Remove first: ") + Parts.NameFor(o, v.Engine)); return; }
                bool objects = PartItems.Active;
                int ty = Parts.TypeOf(i, v.Engine);
                float c = objects ? PartItems.Take(ty) : Storage.TakeBest(ty);
                if (c < 0f) { Notice(L.T("No tenés ", "You don't have ") + Parts.NameOf(ty) + L.T(" en el inventario", " in your inventory")); return; }
                v.parts[i] = c;
                Notice(Parts.NameOf(ty) + L.T(" instalada (", " installed (") + Parts.Pct(c) + ")");
            }
            ChangeOfParts(v);
            LoggerInstance.Msg("Parts of '" + v.root.name + "': " + string.Join(", ", Array.ConvertAll(v.parts, x => x < 0f ? "-" : Parts.Pct(x))));
        }

        void GenerateParts()
        {
            if (PartItems.Active)
            {
                int n = PartItems.Generate(hoodVeh != null ? hoodVeh.Engine : Parts.Four);
                if (n > 0)
                {
                    Notice(n + L.T(" piezas nuevas en tu inventario", " new parts in your inventory"));
                    LoggerInstance.Msg("[Parts] generated " + n + " new parts in the inventory");
                    return;
                }
                Notice(L.T("No pude crear las piezas como objetos del juego (mirá el log)", "Could not create the parts as game items (check the log)"));
                return;
            }
            int kind = hoodVeh != null ? hoodVeh.Engine : Parts.Four;
            for (int i = 0; i < Parts.CountFor(kind == Parts.Diesel); i++)
                Storage.pack.Add(new InPack { type = Parts.TypeOf(i, kind), condition = 0.7f + UnityEngine.Random.value * 0.3f });
            Storage.Save(Persistence.Slot());
            Notice(L.T("Piezas nuevas en la mochila", "New parts in your pack"));
        }

        static string Scene()
        {
            try { return UnityEngine.SceneManagement.SceneManager.GetActiveScene().name; }
            catch (Exception) { return ""; }
        }

        // Ground height at that point (null if nothing was found).
        static float? HeightGround(Vector3 xz, float yRef)
        {
            try
            {
                RaycastHit[] hs = Physics.RaycastAll(new Vector3(xz.x, yRef + 1.5f, xz.z), Vector3.down, 5f);
                float best = float.MaxValue;
                bool exists = false;
                foreach (RaycastHit h in hs)
                {
                    if (h.collider == null || h.collider.isTrigger) continue;
                    string n = h.collider.transform.root.name;
                    if (n.StartsWith("WV_Part_") || n.Contains("Player") || n.Contains("PLAYER")) continue;
                    if (h.distance < best) { best = h.distance; exists = true; }
                }
                if (exists) return yRef + 1.5f - best;
            }
            catch (Exception) { }
            return null;
        }

        void DropPack()
        {
            if (Storage.pack.Count == 0) { Notice(L.T("La mochila está vacía", "Your pack is empty")); return; }
            Camera cam = GameManager.GetMainCamera();
            Transform pj = GameManager.GetPlayerTransform();
            if (cam == null) return;
            Vector3 feet = pj != null ? pj.position : cam.transform.position + Vector3.down * 1.6f;
            Vector3 fr = cam.transform.forward; fr.y = 0f;
            if (fr.sqrMagnitude < 0.01f) fr = Vector3.forward;
            fr.Normalize();
            Vector3 sideSign = new Vector3(fr.z, 0f, -fr.x);
            string sc = Scene();
            int n = 0;
            foreach (InPack m in Storage.pack)
            {
                Vector3 xz = feet + fr * 1.0f + sideSign * (0.35f * (n - (Storage.pack.Count - 1) * 0.5f));
                GameObject go = Hood.CreateObject(m.type);
                float? ground = HeightGround(xz, feet.y);
                float y = (ground.HasValue ? ground.Value : feet.y) + Hood.SemiHeight(go) + 0.01f;
                Vector3 p = new Vector3(xz.x, y, xz.z);
                go.transform.position = p;
                Storage.ground.Add(new Loose { type = m.type, condition = m.condition, scene = sc, pos = p, go = go });
                LoggerInstance.Msg("[Parts] " + Parts.NameOf(m.type) + " dropped at " + p + " (scene '" + sc + "', ground " + (ground.HasValue ? "found" : "not found: using the feet position") + ")");
                n++;
            }
            Storage.pack.Clear();
            Storage.Save(Persistence.Slot());
            Notice(L.T("Piezas dejadas en el suelo", "Parts dropped on the ground"));
        }

        float propsT;
        // Keeps the loose parts in the world: creates them as you approach and remembers where they were left.
        void UpdateProps(float dt)
        {
            if (PartItems.Active)
            {
                PartItems.Ensure(Persistence.Slot());
                PartItems.Sweep(dt);
            }
            propsT -= dt;
            if (propsT > 0f) return;
            propsT = 1.5f * Settings.ScanScale();
            Storage.Ensure(Persistence.Slot());
            if (PartItems.Active && !PartItems.Blocked && Storage.ground.Count > 0)
            {
                // the parts that were lying under the engine (old system) go to the inventory
                for (int i = Storage.ground.Count - 1; i >= 0; i--)
                {
                    Loose sl = Storage.ground[i];
                    if (!PartItems.Give(sl.type, sl.condition)) continue;
                    if (sl.go != null) UnityEngine.Object.Destroy(sl.go);
                    Storage.ground.RemoveAt(i);
                }
                Storage.Save(Persistence.Slot());
                Notice(L.T("Las piezas que estaban en el suelo pasaron a tu inventario", "The parts that were on the ground moved to your inventory"));
            }
            if (PartItems.Active && !PartItems.Blocked && Storage.pack.Count > 0)
            {
                // what was in the old pack goes to the inventory
                for (int i = Storage.pack.Count - 1; i >= 0; i--)
                    if (PartItems.Give(Storage.pack[i].type, Storage.pack[i].condition)) Storage.pack.RemoveAt(i);
                Storage.Save(Persistence.Slot());
                Notice(L.T("Las piezas de la mochila pasaron a tu inventario", "The parts from your pack moved to your inventory"));
            }
            Transform pj = GameManager.GetPlayerTransform();
            if (pj == null) return;
            string sc = Scene();
            foreach (Loose s in Storage.ground)
            {
                if (PartItems.Active || s.scene != sc || s.go != null) continue;
                if ((s.pos - pj.position).sqrMagnitude > 14400f) continue;
                s.go = Hood.CreateObject(s.type);
                s.go.transform.position = s.pos;
                LoggerInstance.Msg("[Parts] " + Parts.NameOf(s.type) + " appears again at " + s.pos);
            }
        }

        // The loose part I'm looking at up close (null if none).
        Loose PartLooked(Vector3 o, Vector3 f, out float cos)
        {
            Loose best = null;
            cos = 0.93f;
            foreach (Loose s in Storage.ground)
            {
                if (s.go == null) continue;
                Vector3 d = s.go.transform.position - o;
                float dist = d.magnitude;
                if (dist > 3f || dist < 0.01f) continue;
                float c = Vector3.Dot(f, d / dist);
                if (c > cos) { cos = c; best = s; }
            }
            return best;
        }

        bool hoodByKey;      // engine menu opened with the debug key (F9): it stays open farther away

        void HandleHood(bool seated)
        {
            hint = "";
            if (seated || job != null) { hoodMenu = false; confirmStore = false; return; }
            Camera cam = GameManager.GetMainCamera();
            if (cam == null) return;
            Vector3 o = cam.transform.position, f = cam.transform.forward;
            KeyCode hotkey = Settings.KeyHood();

            // ---- engine menu open
            if (hoodMenu)
            {
                if (hoodVeh == null || hoodVeh.root == null || hoodVeh.hood == null || (hoodVeh.hood.PointEngine() - o).sqrMagnitude > (hoodByKey ? 400f : 25f))
                {
                    hoodMenu = false;
                    confirmStore = false;
                }
                else
                {
                    if (HandleConfirmStore()) return;
                    if (Keys.Down(KeyCode.Backspace) || Keys.Down(hotkey)) { hoodMenu = false; return; }
                    if (Keys.Down(KeyCode.DownArrow)) selHood = NextHood(selHood, 1);
                    if (Keys.Down(KeyCode.UpArrow)) selHood = NextHood(selHood, -1);
                    if (Keys.Down(KeyCode.Return) || Keys.Down(KeyCode.KeypadEnter))
                    {
                        if (selHood <= Parts.Count) { if (Settings.EasyMode()) EasyPart(hoodVeh, selHood == 0 ? Hood.BatteryPart : selHood - 1); }
                        else if (selHood == Parts.Count + 1) { hoodMenu = false; StartInspect(hoodVeh); }
                        else if (selHood == Parts.Count + 2) { if (PartItems.Active) GenerateParts(); else DropPack(); }
                        else if (selHood == Parts.Count + 3) { confirmStore = true; selConfirm = 1; }
                        else if (selHood == Parts.Count + 4) { hoodMenu = false; StartClean(hoodVeh); }
                        else if (selHood == Parts.Count + 5) CamperAction(hoodVeh);
                        else hoodMenu = false;
                    }
                    return;
                }
            }

            // ---- debug only: F9 opens the engine menu of the closest vehicle (testing without aiming at the engine)
            if (Settings.Debug() && Keys.Down(KeyCode.F9))
            {
                Veh near = null;
                float nd = 15f * 15f;
                foreach (Veh v in vehs.Values)
                {
                    if (!v.isTruck || v.root == null) continue;
                    float dd = (v.root.position - o).sqrMagnitude;
                    if (dd < nd) { nd = dd; near = v; }
                }
                if (near != null) { CreateHood(near); hoodVeh = near; hoodMenu = true; hoodByKey = true; selHood = Parts.Count + 1; PrepareIcons(near.Engine); return; }
            }

            // ---- which truck am I looking at?
            Veh best = null;
            float bestCos = 0.85f;
            foreach (Veh v in vehs.Values)
            {
                if (!v.isTruck || v.root == null) continue;
                if ((v.root.position - o).sqrMagnitude > (v.isBus ? 144f : 49f)) continue;      // the bus is 12.5 m long: its hood is 6 m from its center

                CreateHood(v);
                if (v.hood == null) continue;

                if (!v.hood.opened) continue;                 // the game opens the hood (by holding the click)
                Vector3 point = v.hood.PointEngine();
                Vector3 dir = point - o;
                float dist = dir.magnitude;
                if (dist > 3.4f || dist < 0.01f) continue;
                float c = Vector3.Dot(f, dir / dist);
                if (c > bestCos) { bestCos = c; best = v; }
            }

            float cosPart;
            Loose part = PartLooked(o, f, out cosPart);
            if (part != null && (best == null || cosPart > bestCos))
            {
                hint = "[" + hotkey + "] " + L.T("Recoger ", "Pick up ") + Parts.NameOf(part.type) + " (" + Parts.Pct(part.condition) + ")";
                if (Keys.Down(hotkey))
                {
                    if (!PartItems.Active || !PartItems.Give(part.type, part.condition))
                        Storage.pack.Add(new InPack { type = part.type, condition = part.condition });
                    if (part.go != null) UnityEngine.Object.Destroy(part.go);
                    Storage.ground.Remove(part);
                    Storage.Save(Persistence.Slot());
                    Notice(Parts.NameOf(part.type) + (PartItems.Active ? L.T(" guardada en el inventario", " added to your inventory") : L.T(" guardada en la mochila", " added to your pack")));
                }
                return;
            }
            if (best == null) return;

            hint = "[" + hotkey + "] " + L.T("Revisar el motor", "Inspect the engine");
            if (Keys.Down(hotkey)) { hoodVeh = best; hoodMenu = true; hoodByKey = false; selHood = Parts.Count + 1; PrepareIcons(best.Engine); }
        }

        void CreateHood(Veh v)
        {
            if (!v.isTruck || v.hood != null || v.hoodTried || v.root == null) return;
            v.hoodTried = true;
            VehicleDoor d = v.root.GetComponentInChildren<VehicleDoor>(true);
            Vector3 eye;
            v.hood = Hood.Create(v.root, FrontLocal(v.root, d, out eye), v.isCar);
            ApplyHood(v);
        }

        /// <summary>The engine has another size or place in Mod Options: what goes between it and the bay is made again.</summary>
        void RebuildHood(Veh v)
        {
            v.hood.Discard();
            v.hood = null;
            v.hoodTried = false;
            CreateHood(v);
        }

        static void ApplyHood(Veh v)
        {
            if (v.hood != null && v.parts != null) { v.hood.Apply(v.parts, v.battery); v.hood.SetLoose(Bolts.Get(v), true); }
        }

        bool uiLogged, uiLogged2;

        void DrawHood(float W, float H)
        {
            float e = Ui.Sc;
            if (confirmStore && hoodVeh != null) { DrawGarage(W, H); return; }
            if (trailerMenu) { DrawTrailer(W, H); if (noticeT > 0f) Ui.Notice(W, H, notice, false); return; }
            if (hoodMenu && hoodVeh != null)
            {
                Veh v = hoodVeh;
                float k = 1.08f * e;                                       // 1 unit = 1 pixel of the reference screen (panel 640 x 666)
                string mot = v.Reason();
                int nBtn = 0;
                for (int q = Parts.Count + 1; q < optionsHood.Length; q++) if (!RowHidden(q)) nBtn++;
                bool worn2 = mot == null && v.WornOnes() >= 2;
                string opt = mot == null ? v.OptionalProblem() : null;
                // battery + twelve parts: two columns of seven rows
                int PerCol = v.isBus ? 8 : 7;                               // the bus: one more part (the turbo), eight rows per column
                float rowH = (v.isBus ? 52.2f : 59.7f) * k;
                float yBtn = 579f * k;
                float yEnd = yBtn + nBtn * 39f * k - 8f * k;
                float hPanel = yEnd + 25f * k + 13f * k + 32f * k + (worn2 ? 26f * k : 0f) + (opt != null ? 26f * k : 0f);
                float wPanel = 1180f * k;
                Rect box = new Rect(W * 0.5f - wPanel * 0.5f, H * 0.5f - hPanel * 0.5f, wPanel, hPanel);
                string sub = mot != null ? L.T("No arranca: ", "Won't start: ") + mot
                           : v.SomeMissing ? L.T("El motor está listo para arrancar.", "Engine is ready to start.")
                           : L.T("Todas las piezas están en su lugar. El motor está listo para arrancar.", "All parts are in place. Engine is ready to start.");
                if (!uiLogged) { uiLogged = true; LoggerInstance.Msg("[Ui] drawing the engine screen (first frame)"); }
                Ui.Panel(box, NameOf(v), sub, mot == null ? Ui.Green : Ui.Red, 7, k);
                float wRow = 540f * k;
                bool easy = Settings.EasyMode();
                int first = v.NoBattery ? 1 : 0;                           // the snowmobile has no battery: the list starts at its first part
                for (int i = first; i <= Parts.CountFor(v.isBus); i++)
                {
                    int col = (i - first) / PerCol, rIdx = (i - first) % PerCol;
                    Rect row = new Rect(box.x + 36f * k + col * (wRow + 28f * k), box.y + 125f * k + rIdx * rowH, wRow, rowH);
                    string value; string tag = ""; Color cv = Ui.White, ct = Ui.Gray, cb = Ui.Sage; float bar = 0f;
                    float c = i == 0 ? (v.battery ? v.batteryCondition : -1f) : (v.parts != null ? v.parts[i - 1] : -1f);
                    if (c >= 0f)
                    {
                        value = Parts.Pct(c); bar = c;
                        if (c <= Parts.Min) { cv = ct = cb = Ui.Red; tag = L.T("inservible", "useless"); }
                        else if (c < Parts.Worn) { cv = ct = cb = Ui.Amber; tag = L.T("gastada", "worn"); }
                    }
                    else
                    {
                        int have = i == 0 ? BatteriesInInventory() : (PartItems.Active ? PartItems.HowMany(Parts.TypeOf(i - 1, v.Engine)) : Storage.HowMany(Parts.TypeOf(i - 1, v.Engine)));
                        value = L.T("FALTA", "MISSING"); cv = Ui.Red; ct = Ui.Gray; tag = L.T("tenés ", "you have ") + have;
                    }
                    if (c >= 0f && Bolts.AnyLoose(v, i == 0 ? Hood.BatteryPart : i - 1)) { tag = L.T("floja", "loose"); ct = Ui.Amber; }
                    if (c < 0f && i > 0 && Parts.Optional(i - 1, v.Engine) && string.IsNullOrEmpty(tag)) ct = Ui.Gray;
                    Ui.IconRow(row, v.isBus ? k * 0.88f : k, i == 0 ? 0 : i, i == 0 ? L.T("Batería", "Battery") : Parts.NameFor(i - 1, v.Engine), value, tag, cv, ct, easy && i == selHood, bar, cb, i == 0 ? null : PartIcon(i - 1, v.Engine));
                }
                if (!uiLogged2) { uiLogged2 = true; LoggerInstance.Msg("[Ui] engine screen: rows drawn"); }
                // hairline above the buttons
                Ui.Fill(new Rect(box.x + 36f * k, box.y + 560f * k, wPanel - 72f * k, Mathf.Max(1f, e)), new Color(40f / 255f, 46f / 255f, 48f / 255f, 1f));
                float by = box.y + yBtn;
                for (int j = Parts.Count + 1; j < optionsHood.Length; j++)
                {
                    if (RowHidden(j)) continue;
                    string label = j == Parts.Count + 1 ? L.T("Inspeccionar motor", "Inspect engine")
                                 : j == Parts.Count + 2 ? (PartItems.Active ? L.T("Conseguir piezas nuevas (juego completo)", "Get new parts (full set)") : L.T("Soltar la mochila en el suelo", "Drop the pack on the ground"))
                                 : j == Parts.Count + 3 ? L.T("Guardar el vehículo en el garaje", "Store the vehicle in the garage")
                                 : j == Parts.Count + 4 ? L.T("Limpiar la nieve", "Clean the snow") + " (" + Mathf.RoundToInt(v.level * 100f) + " %)"
                                 : j == Parts.Count + 5 ? CamperRowLabel(v) : L.T("Salir", "Exit");
                    float bw = Mathf.Max(227f * k, Ui.TextWidth(Ui.Upper(label), Ui.FontFit(19f, k), false) + 70f * k);
                    Ui.ButtonPaint(new Rect(box.x + (wPanel - bw) * 0.5f, by, bw, 31f * k), k, label, j == selHood);
                    by += 39f * k;
                }
                string inv = PartItems.Active ? L.T("Piezas del motor en tu inventario: ", "Engine parts in your inventory: ") + PartItems.Total() : L.T("Mochila: ", "Pack: ") + Storage.Summary();
                float iy = box.y + yEnd + 25f * k;
                if (noticeT > 0f)                                          // what has just happened (a part that can't come off yet...) in the place of these lines
                {
                    Ui.Hint(W, iy + ((worn2 ? 13f : 0f) + (opt != null ? 13f : 0f)) * k - 25f * e, notice);
                    worn2 = false; opt = null;
                }
                else Ui.Text(new Rect(box.x, iy - 13f * k, wPanel, 26f * k), inv, Ui.FontFit(17f, k), new Color(0.78f, 0.8f, 0.8f), TextAnchor.MiddleCenter, false);
                if (worn2)
                {
                    iy += 26f * k;
                    Ui.Text(new Rect(box.x, iy - 13f * k, wPanel, 26f * k), L.T("Hay ", "There are ") + v.WornOnes() + L.T(" piezas gastadas: puede costar arrancar", " worn parts: starting may take a few tries"), Ui.FontFit(17f, k), Ui.Amber, TextAnchor.MiddleCenter, false);
                }
                if (opt != null)
                    Ui.Text(new Rect(box.x, iy + 13f * k, wPanel, 26f * k), opt, Ui.FontFit(17f, k), Ui.Amber, TextAnchor.MiddleCenter, false);
                string enter = !easy || selHood > Parts.Count ? L.T("Elegir", "Select")
                             : (selHood == 0 ? v.battery : v.parts != null && v.parts[selHood - 1] >= 0f) ? L.T("Sacar", "Take off") : L.T("Poner", "Put on");
                Ui.KeysBelow(box, L.T("Flechas", "Arrows"), L.T("Mover", "Move"), "Enter", enter, Settings.KeyHood().ToString(), L.T("Cerrar", "Close"));
                return;
            }

            if (garageMenu) { DrawGarage(W, H); if (noticeT > 0f) Ui.Notice(W, H, notice, false); return; }
            string line = noticeT > 0f ? notice : hint;
            if (!string.IsNullOrEmpty(line))
            {
                if (noticeT > 0f) Ui.Notice(W, H, line, false);
                else Ui.Hint(W, H * 0.62f, line);
            }
        }

        void DrawMenu(float W, float H)
        {
            float e = Ui.Sc;
            float[] height = { 46f * e, 58f * e, 46f * e, 46f * e, 58f * e, 46f * e, 42f * e };
            float sum = 0f;
            foreach (float a in height) sum += a;
            float hPanel = 82f * e + sum + 56f * e + 14f * e;
            Rect box = new Rect(W * 0.5f - 270f * e, H * 0.5f - hPanel * 0.5f, 540f * e, hPanel);
            bool dark = Settings.AuroraOnly() && !AuroraGate.Active();            // (nothing is broken: there is no power)
            string state = dark ? L.T("Sin aurora no hay energía", "No power without an aurora") : current.Broken ? L.T("Averiada: ", "Broken: ") + current.Reason() : current.isRunning ? L.T("Motor encendido", "Engine on") : L.T("Motor apagado", "Engine off");
            if (current.battery) state += "   ·   " + L.T("Batería ", "Battery ") + Parts.Pct(current.batteryCondition);
            Rect u = Ui.Panel(box, L.T("Vehículo", "Vehicle"), state, current.Broken ? Ui.Red : current.isRunning ? Ui.Green : Ui.Accent);
            float y = u.y;
            for (int i = 0; i < options.Length; i++)
            {
                Rect row = new Rect(u.x, y, u.width, height[i]);
                y += height[i];
                string value = ""; Color cv = Ui.Gray; float bar = -1f; Color cb = Ui.Green;
                if (i == 0)
                {
                    if (startsT > 0f) { value = L.T("ARRANCANDO", "STARTING"); cv = Ui.Yellow; }
                    else if (dark) { value = L.T("SIN ENERGÍA", "NO POWER"); cv = Ui.Red; }
                    else if (current.Broken) { value = L.T("AVERIADO", "BROKEN"); cv = Ui.Red; }
                    else if (current.isRunning) { value = L.T("ENCENDIDO", "ON"); cv = Ui.Green; }
                    else { value = L.T("APAGADO", "OFF"); cv = Ui.Gray; }
                }
                else if (i == 1)
                {
                    value = Mathf.RoundToInt(current.level * 100f) + " %"; bar = current.level; cb = new Color(0.72f, 0.86f, 1f); cv = cb;
                }
                else if (i == 2)
                {
                    bool on = current.dashboard != null && current.dashboard.lights;
                    value = on ? L.T("ENCENDIDAS", "ON") : L.T("APAGADAS", "OFF"); cv = on ? Ui.Green : Ui.Gray;
                }
                else if ((i == 3 && (current.isBus || current.Sled)) || (i == 5 && current.Sled)) value = L.T("NO TIENE", "NONE");
                else if (i == 3)
                {
                    bool on = current.dashboard != null && current.dashboard.ac;
                    value = on ? L.T("ENCENDIDO", "ON") : L.T("APAGADO", "OFF"); cv = on ? Ui.Green : Ui.Gray;
                }
                else if (i == 5)
                {
                    bool on = current.dashboard != null && current.dashboard.dome;
                    value = on ? L.T("ENCENDIDA", "ON") : L.T("APAGADA", "OFF"); cv = on ? Ui.Green : Ui.Gray;
                }
                else if (i == 4)
                {
                    float f = current.fuel;
                    cv = cb = f > 0.25f ? Ui.Green : f > 0.1f ? Ui.Yellow : Ui.Red;
                    value = Mathf.RoundToInt(f * current.Liters) + " L / " + Mathf.RoundToInt(current.Liters) + " L";
                    bar = f;
                }
                string names = i == 1 ? (current.level > 0.02f ? L.T("Nieve (se limpia desde afuera)", "Snow (clean it from outside)") : (Settings.Debug() ? L.T("Poner la nieve", "Add snow") : L.T("Nieve", "Snow"))) : i == 3 && current.Heater ? L.T("Calefacción", "Heater") : NameOption(i);
                Ui.Row(row, names, value, cv, i == sel, bar, cb);
            }
            Ui.Footer(box, L.T("Flechas", "Arrows"), L.T("Mover", "Move"), "Enter", L.T("Elegir", "Select"), Settings.KeyMenu().ToString(), L.T("Cerrar", "Close"));
        }

        void ToggleSnow()
        {
            if (current == null || root == null) return;
            // cleaning the snow is now done from outside (a timed action); from the seat it can only be added, in debug mode
            if (current.level > 0.02f)
            {
                Notice(L.T("Salí del vehículo, abrí el capó y limpiá la nieve desde el menú del motor (", "Get out, open the hood and clean the snow from the engine menu (") + Settings.KeyHood() + ")");
                return;
            }
            if (!Settings.Debug())
            {
                Notice(L.T("La nieve vuelve sola con el tiempo y las nevadas", "Snow comes back on its own with time and snowfall"));
                return;
            }
            bool remove = current.level > 0.02f;
            current.level = remove ? 0f : 1f;
            current.hour = Climate.Hours();
            Snow.Apply(root, current.level);
            SavePosition();
            Notice(remove ? L.T("Nieve quitada (vuelve con el tiempo y las nevadas)", "Snow removed (it comes back over time and with snowfall)") : L.T("Nieve puesta", "Snow added"));
            LoggerInstance.Msg("Snow of '" + root.name + "': " + (remove ? "REMOVED" : "added"));
        }

        float snowT;
        // Snow builds up again with in-game hours and, faster, if it is snowing.
        void UpdateSnow(float dt)
        {
            snowT -= dt;
            if (snowT > 0f) return;
            snowT = 5f;
            float h = Climate.Hours();
            if (h < 0f) return;
            float pace = Climate.Pace();
            foreach (Veh v in vehs.Values)
            {
                if (v.root == null) continue;
                if (v.hour < 0f) v.hour = h;
                if (v == cleaning) { v.hour = h; continue; }          // being cleaned: the time that passes must not bring the snow back
                float dh = h - v.hour;
                v.hour = h;
                if (dh <= 0f || v.level >= 1f) continue;
                if (driving && Mathf.Abs(vel) > 1f && (v == current || (v.tug != null && v.tug == current))) continue;   // it doesn't build up while moving
                v.level = Mathf.Min(1f, v.level + Mathf.Min(dh, 72f) * pace);
                if (Mathf.Abs(v.level - v.levelSaved) >= 0.04f || v.level >= 1f)
                {
                    Snow.Apply(v.root, v.level);
                    SaveVeh(v);
                }
            }
        }

        /// <summary>The upkeep of the sounds, also with the game paused: clips getting ready, fades, an engine running down.</summary>
        void SoundTick()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            SoundBank.Tick();
            FadeOut.Tick(dt);
            engine.Tick(dt);
        }

        float startsT, autoStartT;
        float offT;
        bool startsOk;
        int startsN;

        void ToggleEngine()
        {
            if (current == null || startsT > 0f) return;
            if (current.isRunning)
            {
                current.isRunning = false;
                engine.ShutDown();
                SavePosition();
                offT = 0f;
                Notice(L.T("Motor apagado", "Engine off"));
                return;
            }
            string mot = current.Reason();
            if (mot != null) { Notice(L.T("No arranca: ", "Won't start: ") + mot); return; }
            if (current.WithoutFuel) { Notice(L.T("No arranca: sin combustible", "Won't start: out of fuel")); return; }

            // with several worn parts (below 50 %) it gets harder and harder to start
            int n = current.WornOnes();
            float fail = n >= 2 ? Mathf.Min(0.8f, 0.1f + 0.2f * (n - 1)) : 0f;
            startsOk = UnityEngine.Random.value >= fail;
            startsN = n;
            engine.PlayStarter(current, startsOk);
            startsT = startsOk ? EngineVoice.RunsAt(Engine.Kind(current)) : 2.6f;
            menuOpen = false;
        }

        /// <summary>After the starter sound: really starts (or not, if it failed).</summary>
        void UpdateStarter(float dt)
        {
            if (startsT <= 0f) return;
            startsT -= dt;
            if (startsT > 0f) return;
            startsT = 0f;
            if (current == null || root == null) return;
            if (startsOk)
            {
                current.isRunning = true;
                engine.TurnOn(current);
                SavePosition();
                Notice(L.T("Motor encendido", "Engine on"));
            }
            else Notice(L.T("El motor no arranca, probá de nuevo (hay ", "The engine won't start, try again (") + startsN + L.T(" piezas gastadas)", " worn parts)"));
        }

        public override void OnGUI()
        {
            if (driving && current == null) return;
            if (Event.current == null || Event.current.type != EventType.Repaint) return;
            try
            {
                DevGui();
                float W = Screen.width, H = Screen.height;
                Ui.Start();
                if (inspecting) { DrawInspect(W, H); return; }
                if (Keys.Taken) return;            // nothing of ours over the game's screens
                if (!driving) { DrawHood(W, H); return; }

                if (menuOpen) { DrawMenu(W, H); return; }
                if (Radio.menu) { Radio.Draw(W, H); return; }

                if (current.dashboard != null && current.dashboard.inAdjust)
                {
                    Ui.Calibration(W, H, current.dashboard.TextAdjust());
                    return;
                }
                if (dashboardLine.Length > 0) Ui.Hint(W, H * 0.56f, dashboardLine);
                if (Settings.GearHud() && current.isRunning) DrawGear(W, H);

                string line = null;
                bool alert = false;
                if (noticeT > 0f) line = notice;
                else if (startsT > 0f) line = L.T("Arrancando...", "Starting...");
                else if (current.Broken) { line = L.T("No arranca: ", "Won't start: ") + current.Reason() + (Settings.AuroraOnly() && !AuroraGate.Active() ? "" : L.T(" (abrí el capó y revisá el motor con ", " (open the hood and check the engine with ") + Settings.KeyHood() + ")"); alert = true; }
                else if (!current.isRunning && offT < 5f) line = L.T("Motor apagado - ", "Engine off - ") + Settings.KeyMenu() + L.T(" abre el menú del vehículo", " opens the vehicle menu");
                if (line != null) Ui.Notice(W, H, line, alert);
            }
            catch (Exception e)
            {
                if (!errorLogged) { errorLogged = true; LoggerInstance.Error("Error drawing the menu: " + e); }
            }
        }

        // ------------------------------------------------------------------ detection

        bool IsSeated(out VehicleDoor door)
        {
            door = null;
            inVeh = GameManager.GetPlayerInVehicle();
            if (inVeh == null) return false;
            if (inVeh.IsEntering() || inVeh.IsTransitioning) enteringT = Time.realtimeSinceStartup;
            if (!inVeh.IsInside() || inVeh.IsEntering() || inVeh.IsTransitioning) return false;
            door = inVeh.m_VehicleDoorUsed;
            return door != null && door.m_CameraDummy != null;
        }

        // Front of the vehicle, level with the horizon. 'eye' = driver's seat.
        static Vector3 Front(Transform r, VehicleDoor door, out Vector3 eye)
        {
            return Flat(r.TransformDirection(FrontLocal(r, door, out eye)));
        }

        // Front of the vehicle in its own space, along its floor: perpendicular to the line joining the left and right seats. What is hung on
        // the vehicle takes this one: with the other, on a slope, the engine and the headlight beams came out leaning against the body.
        static Vector3 FrontLocal(Transform r, VehicleDoor door, out Vector3 eye)
        {
            Vector3 right = Vector3.zero;
            Transform lft = null, rgt = null;
            foreach (Transform h in r.GetComponentsInChildren<Transform>(true))
            {
                if (h.name == "FrontLeftCameraDummy") lft = h;
                else if (h.name == "FrontRightCameraDummy") rgt = h;
            }
            eye = lft != null ? lft.position : r.position + Vector3.up;
            if (door != null && door.m_CameraDummy != null) eye = door.m_CameraDummy.transform.position;
            if (Bus.Is(r) || OwnCar.Of(r) != null) return Vector3.forward;       // the bus has one seat, and our own cars are measured: they look straight down +Z

            if (lft != null && rgt != null)
            {
                right = r.InverseTransformPoint(rgt.position) - r.InverseTransformPoint(lft.position);
            }
            else if (door != null && door.m_ExitPoint != null && door.m_CameraDummy != null)
            {
                Vector3 towardOutward = r.InverseTransformPoint(door.m_ExitPoint.transform.position) - r.InverseTransformPoint(door.m_CameraDummy.transform.position);
                bool left = door.name.Contains("Left");
                right = left ? -towardOutward : towardOutward;
            }
            right.y = 0f;
            return right.sqrMagnitude > 0.01f ? Vector3.Cross(right.normalized, Vector3.up) : Vector3.forward;
        }

        // Positions of the two front seats (the steering wheel is in front of one of them).
        static Vector3[] Eyes(Transform r, VehicleDoor door)
        {
            var l = new List<Vector3>();
            if (door != null && door.m_CameraDummy != null) l.Add(door.m_CameraDummy.transform.position);
            foreach (Transform h in r.GetComponentsInChildren<Transform>(true))
            {
                if (h.name != "FrontLeftCameraDummy" && h.name != "FrontRightCameraDummy") continue;
                bool repeated = false;
                foreach (Vector3 q in l) if ((q - h.position).sqrMagnitude < 0.01f) repeated = true;
                if (!repeated) l.Add(h.position);
            }
            if (l.Count == 0) l.Add(r.position + Vector3.up);
            return l.ToArray();
        }

        Veh GetVeh(Transform r)
        {
            int id = r.GetInstanceID();
            Veh v;
            if (vehs.TryGetValue(id, out v) && v.root == r) return v;
            v = new Veh { root = r, orig = r.position };
            Data d = Persistence.Find(Persistence.Slot(), v.orig);
            v.isRunning = d != null && d.isRunning;
            v.steering = d != null ? d.steering : 0f;
            v.level = d != null ? d.level : 1f;
            v.isTruck = IsTruckRoot(r);
            v.isCar = v.isTruck && IsCarRoot(r);
            v.isBus = v.isTruck && Bus.Is(r); OwnCar ours = OwnCar.Of(r); v.own = v.isTruck || (ours != null && ours.trailer != null) ? ours : null;
            v.battery = d != null && d.battery && !v.NoBattery;
            v.batteryCondition = d != null ? d.batteryCondition : 1f;
            v.fuel = d != null ? d.fuel : 0.4f;
            if (v.isTruck) v.parts = d != null && d.parts != null ? d.parts : Parts.InitialFor(v);
            // a list saved before the turbo existed (Parts.Upgrade marks it -2): the bus gets the turbo it was found with, the others none
            if (v.parts != null) for (int s = Parts.Turbo; s < Parts.Count && s < v.parts.Length; s++) if (v.parts[s] < -1.5f) v.parts[s] = v.isBus ? Parts.InitialBus(v.orig)[s] : -1f;
            if (v.isBus && d == null) v.fuel = 0.08f;          // years in the yard: almost nothing left in the tank
            v.levelSaved = v.level;
            v.hour = d != null ? d.hour : -1f;
            vehs[id] = v;
            return v;
        }

        void PrepareBody(Veh v, VehicleDoor door)
        {
            if (v.bodyTried) return;
            v.bodyTried = true;
            try
            {
                Vector3 eye;
                v.body = Body.Create(v.root, Eyes(v.root, door), FrontLocal(v.root, door, out eye));
                if (v.body != null) { v.body.kind = v.Kind; v.body.Apply(v.steering); }
            }
            catch (Exception e) { LoggerInstance.Warning("Could not prepare the steering wheel/wheels of '" + v.root.name + "': " + e.Message); }
        }

        void Begin(VehicleDoor door)
        {
            // The truck is the "ENCAMPMENT_..." ancestor of the door (otherwise, the direct parent).
            root = RootOf(door);
            dummyCam = door.m_CameraDummy.transform;

            vpCam = GameManager.GetVpFPSCamera();
            vp_FPSPlayer fps = GameManager.GetVpFPSPlayer();
            ctrl = fps != null ? fps.GetComponent<vp_FPSController>() : null;
            playerRoot = ctrl != null ? ctrl.transform.root : null;

            if (root == null || ctrl == null || vpCam == null)
            {
                LoggerInstance.Warning("Could not set up driving (truck=" + (root != null) + ", controller=" + (ctrl != null) + ", camera=" + (vpCam != null) + ").");
                return;
            }

            RestoreOne(root, door);   // in case you sat down before the scan put it back in place

            Vector3 eye;
            Vector3 fwd = Front(root, door, out eye);
            fwdLocal = FrontLocal(root, door, out eye);

            vel = 0f;
            camApplied = Vector3.zero;
            normalSmooth = Vector3.up;
            susOn = false; susVelPrev = 0f; susAcc = 0f; susLat = 0f; susLand = 0f; air = false; bodyVy = 0f;
            physicsOn = false; restT = 0f;
            BorderPrepare();
            velV = 0f; withoutGroundT = 0f; goodT = 0f; hasGood = true; lastGood = root.position; lastRotGood = root.rotation;
            driving = true;
            saveT = 0f;
            menuOpen = false;

            seen.Add(root.GetInstanceID());
            current = GetVeh(root);
            StopIdle(current);                       // from now on the engine sound is the one of the cabin
            Engine.Prepare(current);
            Cfg.CarNow = current.isCar;
            Cfg.BusNow = current.isBus;
            Cfg.Own = current.own;
            LoggerInstance.Msg("[Options] " + Settings.Describe(current.Kind));
            CaptureObjects(fwd);
            Hierarchy.Dump(root);
            PrepareBody(current, door);
            if (current.isRunning) engine.TurnOn(current);
            autoStartT = Settings.StartOnSit() && current.isTruck && !current.isRunning ? 0.8f : 0f;

            int fixedOnes = 0, total = 0;
            foreach (MeshRenderer mr in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                total++;
                if (mr.isPartOfStaticBatch) fixedOnes++;
            }
            LoggerInstance.Msg("Driving ENABLED on '" + root.name + "'. Front (world): " + fwd + ". Engine " + (current.isRunning ? "on" : "off") + ". Meshes: " + total + ", statically batched: " + fixedOnes);
            if (fixedOnes > 0)
                LoggerInstance.Warning("There are " + fixedOnes + " statically batched meshes (static batching): those parts would NOT move with the truck. Report it to the author.");
        }

        string dashboardLine = "";
        float accelCurrent;

        void HandleDashboard(float dt)
        {
            dashboardLine = "";
            Veh v = current;
            if (v == null || !v.isTruck || root == null) return;
            v.dashboardT += dt;
            if (v.dashboard == null)
            {
                if (v.dashboardTried || v.dashboardT < 0.4f) return;
                v.dashboardTried = true;
                Camera c0 = GameManager.GetMainCamera();
                if (c0 != null) v.dashboard = Dashboard.Create(v.root, fwdLocal, c0.transform.position, v.isCar);
                if (v.dashboard == null) return;
                v.dashboard.Resume();
            }
            Dashboard t = v.dashboard;
            Camera cam = GameManager.GetMainCamera();
            bool broken = v.Broken;
            bool noPower = !HasPower(v);       // 1.8.22: lights and A/C need the battery, not every part of the engine
            t.fuel = v.fuel;
            t.gearRpm = gearbox.DisplayRpm(); t.gearLabel = gearbox.Label();
            t.Update(v.isRunning && !broken && !v.WithoutFuel, noPower, vel, accelCurrent, Cfg.F(Cfg.VelMaxKmh, Cfg.CarVelMaxKmh), dt);
            if (menuOpen) return;
            if (Radio.menu) { Radio.HandleMenu(); return; }
            if (!t.inAdjust && t.own == null && Keys.Down(Settings.KeyDashboard())) { t.StartAdjust(); return; }
            if (t.inAdjust)
            {
                string m = t.ProcessAdjust(cam);
                if (m != null) Notice(m);
                return;
            }
            if (KeyAim(v)) return;
            int which;
            string txt = t.Aim(cam, broken, out which);
            // the game's own radio (the one that shows "Radio" when you aim at it): the click opens the mod's radio menu
            if (txt == null && GameRadioLooked())
            {
                if (Keys.Click(0)) Radio.Open();
                return;
            }
            if (txt == null) return;
            dashboardLine = txt;
            if (Keys.Click(0))
                Notice(which == Dashboard.Lights ? t.ToggleLights(noPower) : which == Dashboard.Trunk ? t.ToggleTrunk() : which == Dashboard.Dome ? t.ToggleDome(HasPower(v)) : t.ToggleAc(noPower));
        }

        readonly HashSet<string> lookedNames = new HashSet<string>();

        /// <summary>True if the object under the crosshair is the radio of the dashboard (found by the game's own aim: name or label "Radio").</summary>
        bool GameRadioLooked()
        {
            try
            {
                PlayerManager pm = GameManager.GetPlayerManagerComponent();
                if (pm == null) return false;
                GameObject o = pm.GetInteractiveObjectUnderCrosshairs(3f);
                string h = null;
                try { h = pm.GetInteractiveObjectHoverText(); } catch (Exception) { }
                string chain = "";
                if (o != null)
                {
                    int i = 0;
                    for (Transform tr = o.transform; tr != null && i < 4; tr = tr.parent, i++) chain += (i > 0 ? " < " : "") + tr.name;
                }
                if (chain.Length > 0 && lookedNames.Count < 25 && lookedNames.Add(chain + " | " + h))
                    LoggerInstance.Msg("[Radio] aiming at: '" + chain + "' (text '" + h + "')");
                if (chain.ToLowerInvariant().Contains("radio")) return true;
                return o != null && !string.IsNullOrEmpty(h) && h.Trim().ToLowerInvariant() == "radio";
            }
            catch (Exception) { return false; }
        }

        // ------------------------------------------------------------------ fuel

        /// <summary>Burns fuel while the engine is running: little at idle, more with speed.</summary>
        void Consume(float dt, bool on)
        {
            if (current == null || !current.isTruck || !Settings.UseFuel()) return;
            if (!current.isRunning) return;
            if (!on && current.WithoutFuel)
            {
                current.isRunning = false;
                engine.ShutDown();
                Notice(L.T("Se acabó el combustible", "Out of fuel"));
                SavePosition();
                return;
            }
            if (!on) return;
            // consumption by distance (configurable km per liter) plus a little at idle (0.2 mL per second)
            float liters = Mathf.Abs(vel) * dt / (Settings.Tune(current.Kind).kmPerLiter * 1000f) + 0.0002f * dt;
            current.fuel = Mathf.Max(0f, current.fuel - liters / current.Liters);
            if (current.fuel < 0.1f && !current.noticeLow) { current.noticeLow = true; Notice(L.T("Combustible bajo", "Low fuel")); }
            if (current.fuel >= 0.12f) current.noticeLow = false;
            if (current.fuel <= 0.001f)
            {
                current.fuel = 0f;
                current.isRunning = false;
                engine.ShutDown();
                Notice(L.T("Se acabó el combustible", "Out of fuel"));
                SavePosition();
            }
        }

        readonly SoundLoad soundLoad = new SoundLoad();
        float scanningPumpT;
        Veh filling;
        readonly List<Jerry.Can> cans = new List<Jerry.Can>();
        float jerryScanT;
        bool pumpsOn;
        Vector3 pumpsAt;

        /// <summary>Searches once for fuel pumps around the player (the only time the world is searched for them).</summary>
        void ActivatePumps(Vector3 o)
        {
            Pumps.Scan(o, 15f, true);
            pumpsAt = o;
            pumpsOn = Pumps.near.Count > 0;
            if (pumpsOn) Notice(L.T("Gasolinera activada: mirá el surtidor y mantené el clic para cargar", "Gas station on: look at the pump and hold click to fill up"));
            else Notice(L.T("No hay ningún surtidor cerca", "There is no fuel pump nearby"));
            LoggerInstance.Msg("[Fuel] gas stations turned on by the player: " + Pumps.near.Count + " pump(s) within 15 m");
        }

        /// <summary>The player is close to a truck's fuel cap and looking at it.</summary>
        bool LookingAtCap(Vector3 o, Vector3 f)
        {
            foreach (Veh t in vehs.Values)
            {
                if (!t.isTruck || t.root == null || t.tank == null) continue;
                Vector3 d = t.tank.Point() - o;
                float dist = d.magnitude;
                if (dist > 3f || dist < 0.05f) continue;
                if (Vector3.Dot(f, d / dist) > 0.85f) return true;
            }
            return false;
        }

        void CutLoad()
        {
            soundLoad.Play(false, Vector3.zero);
            if (filling != null) { SaveVeh(filling); filling = null; }
            Stations.Save();
        }

        /// <summary>"   ·   Station: 230 L" when the fuel at gas stations is limited.</summary>
        static string StationText(float left)
        {
            if (float.IsInfinity(left)) return "";
            return "   ·   " + L.T("Gasolinera: ", "Station: ") + Mathf.FloorToInt(left) + " L";
        }

        /// <summary>Truck next to a pump + open fuel cap + looking at the pump = hold click to fill up.</summary>
        void HandleFuel(bool seated)
        {
            if (seated || job != null || !Settings.UseFuel()) { CutLoad(); return; }
            Camera cam = GameManager.GetMainCamera();
            if (cam == null) { CutLoad(); return; }
            Vector3 o = cam.transform.position, f = cam.transform.forward;

            bool hasTruck = false;
            foreach (Veh t in vehs.Values)
                if (t.isTruck && t.root != null && (t.root.position - o).sqrMagnitude < 400f) { hasTruck = true; break; }
            // jerry cans in the inventory (checked twice a second)
            jerryScanT -= Time.unscaledDeltaTime;
            if (jerryScanT <= 0f) { jerryScanT = 0.5f; Jerry.Find(cans); }
            bool hasCan = cans.Count > 0;

            // the pumps found stay valid while the player is around them; far away they are forgotten
            if (pumpsOn && (o - pumpsAt).sqrMagnitude > 45f * 45f) { pumpsOn = false; Pumps.near.Clear(); }
            if (!hasTruck && !(hasCan && Settings.JerryAtPumps())) { CutLoad(); return; }

            foreach (Veh t in vehs.Values)
            {
                if (!t.isTruck || t.root == null || (t.root.position - o).sqrMagnitude > 400f) continue;
                if (!t.tankTried) { t.tankTried = true; t.tank = t.isBus ? Tank.CreateBus(t.root) : Tank.Create(t.root); }
                if (t.tank != null) t.tank.Update();
            }

            // 1.8.0: the world is no longer searched for pumps all the time (it cost frames); the player turns the gas stations on
            // with a key, which searches once around them
            KeyCode pk = Settings.KeyPumps();
            if (pk != KeyCode.None && Keys.Down(pk) && !menuOpen && !hoodMenu && !inspecting && !Radio.menu) ActivatePumps(o);

            if (hasTruck && hasCan && PourFromCan(o, f)) return;

            if (!pumpsOn)
            {
                if (hasTruck && pk != KeyCode.None && LookingAtCap(o, f))
                    hint = "[" + pk + "] " + L.T("Activar gasolineras: busca un surtidor cerca", "Turn on gas stations: looks for a pump nearby");
                CutLoad();
                return;
            }

            Pumps.Pump crosshair = null;
            float bestCos = 0.8f;
            foreach (Pumps.Pump b in Pumps.near)
            {
                Vector3 dir = b.center - o;
                float d = dir.magnitude;
                if (d > 5.5f || d < 0.01f) continue;
                float c = Vector3.Dot(f, dir / d);
                if (c > bestCos) { bestCos = c; crosshair = b; }
            }
            if (crosshair == null) { CutLoad(); return; }
            if (Settings.PumpsAuroraOnly() && !AuroraGate.Active())
            {
                hint = L.T("La bomba no tiene energía: solo funciona durante la aurora", "The pump has no power: it only works during an aurora");
                CutLoad();
                return;
            }

            Veh veh = null;
            float bestD = 1e9f;
            foreach (Veh t in vehs.Values)
            {
                if (!t.isTruck || t.root == null || t.tank == null) continue;
                Vector3 p = t.tank.Point() - crosshair.center;
                p.y = 0f;
                float dd = p.magnitude;
                if (dd < bestD) { bestD = dd; veh = t; }
            }
            // the truck is not ready to be filled at the pump (far away, cap closed or full): a jerry can can be filled instead
            bool truckReady = veh != null && bestD <= 5f && veh.tank.open && veh.fuel < 0.999f;
            if (!truckReady && hasCan && FillCan(crosshair)) return;
            if (veh == null) { CutLoad(); return; }
            if (bestD > 5f) { hint = L.T("Acercá el vehículo al surtidor, con la tapa del tanque de ese lado", "Park the vehicle next to the pump, with its fuel cap on that side"); CutLoad(); return; }
            if (!veh.tank.open) { hint = L.T("Abrí la tapa del tanque del vehículo (mantené el clic sobre ella)", "Open the vehicle's fuel cap (hold the click on it)"); CutLoad(); return; }

            if (veh.fuel >= 0.999f) { hint = L.T("Tanque lleno (", "Tank full (") + Mathf.RoundToInt(veh.Liters) + " L)"; CutLoad(); return; }

            float stationLeft = Stations.Left(crosshair.center);
            if (stationLeft <= 0.01f) { hint = L.T("La gasolinera está vacía", "The gas station is empty"); CutLoad(); return; }
            hint = L.T("[Mantené el clic] Cargar combustible: ", "[Hold click] Fill up: ") + Mathf.RoundToInt(veh.fuel * 100f) + " %  (" + Mathf.RoundToInt(veh.fuel * veh.Liters) + " L)" + StationText(stationLeft);
            if (Keys.Mouse(0))
            {
                filling = veh;
                float got = Stations.Take(crosshair.center, Mathf.Min(DataTank.Airflow * Time.deltaTime, (1f - veh.fuel) * veh.Liters));
                veh.fuel = Mathf.Min(1f, veh.fuel + got / veh.Liters);
                if (Stations.Left(crosshair.center) <= 0.01f && veh.fuel < 0.999f) { Notice(L.T("La gasolinera se quedó sin combustible", "The gas station ran out of fuel")); CutLoad(); return; }
                veh.noticeLow = false;
                soundLoad.Play(true, crosshair.center);
                if (veh.fuel >= 0.999f) { veh.fuel = 1f; Notice(L.T("Tanque lleno", "Tank full")); CutLoad(); }
            }
            else CutLoad();
        }

        /// <summary>Looking at the open fuel cap of a truck with a jerry can in the inventory: hold click to pour it in (the can keeps 1 %).</summary>
        bool PourFromCan(Vector3 o, Vector3 f)
        {
            try
            {
                LiquidItem li = Jerry.FullestPourable(cans);
                if (li == null) return false;
                Veh best = null;
                float bestC = 0.9f;
                foreach (Veh t in vehs.Values)
                {
                    if (!t.isTruck || t.root == null || t.tank == null || !t.tank.open) continue;
                    Vector3 d = t.tank.Point() - o;
                    float dist = d.magnitude;
                    if (dist > 3.2f || dist < 0.05f) continue;
                    float c = Vector3.Dot(f, d / dist);
                    if (c > bestC) { bestC = c; best = t; }
                }
                if (best == null) return false;
                if (best.fuel >= 0.999f) { hint = L.T("Tanque lleno (", "Tank full (") + Mathf.RoundToInt(best.Liters) + " L)"; CutLoad(); return true; }

                float have = Jerry.Available(li);
                hint = L.T("[Mantené el clic] Verter el bidón en el tanque: ", "[Hold click] Pour the jerry can into the tank: ") + have.ToString("0.0") + " L";
                if (Keys.Mouse(0))
                {
                    float liters = Mathf.Min(DataTank.Airflow * Time.deltaTime, have, (1f - best.fuel) * best.Liters);
                    filling = best;
                    best.fuel = Mathf.Min(1f, best.fuel + liters / best.Liters);
                    best.noticeLow = false;
                    Jerry.Set(li, Jerry.Amount(li) - liters);
                    soundLoad.Play(true, best.tank.Point());
                    if (best.fuel >= 0.999f) { best.fuel = 1f; Notice(L.T("Tanque lleno", "Tank full")); CutLoad(); }
                    else if (Jerry.Available(li) <= 0.01f) { Notice(L.T("El bidón quedó casi vacío (1 %)", "The jerry can is almost empty (1 %)")); CutLoad(); }
                }
                else CutLoad();
                return true;
            }
            catch (Exception e) { if (Cfg.DebugLog) LoggerInstance.Warning("[Jerry] pour: " + e.Message); return false; }
        }

        /// <summary>Looking at a pump with a jerry can in the inventory: hold click to fill it.</summary>
        bool FillCan(Pumps.Pump pump)
        {
            try
            {
                if (!Settings.JerryAtPumps()) return false;
                LiquidItem li = Jerry.EmptiestFillable(cans);
                if (li == null) return false;
                float cap = Jerry.Capacity(li), vol = Jerry.Amount(li);
                float stationLeft = Stations.Left(pump.center);
                if (stationLeft <= 0.01f) { hint = L.T("La gasolinera está vacía", "The gas station is empty"); CutLoad(); return true; }
                hint = L.T("[Mantené el clic] Llenar el bidón: ", "[Hold click] Fill the jerry can: ") + vol.ToString("0.0") + " L / " + cap.ToString("0.0") + " L" + StationText(stationLeft);
                if (Keys.Mouse(0))
                {
                    Jerry.Set(li, Mathf.Min(cap, vol + Stations.Take(pump.center, Mathf.Min(DataTank.Airflow * Time.deltaTime, cap - vol))));
                    soundLoad.Play(true, pump.center);
                    if (Jerry.Amount(li) >= cap - 0.01f) { Jerry.Set(li, cap); Notice(L.T("Bidón lleno", "Jerry can full")); CutLoad(); }
                }
                else CutLoad();
                return true;
            }
            catch (Exception e) { if (Cfg.DebugLog) LoggerInstance.Warning("[Jerry] fill: " + e.Message); return false; }
        }

        // ---- field of view while seated (Mod Options): the game's own view plus the degrees chosen; back to it when you get out
        float fovRenderBase = -1f, fovCamBase = -1f;

        void FovTick(bool late)
        {
            try
            {
                float add = driving && current != null ? Settings.FovOffset() : 0f;
                Camera cam = GameManager.GetMainCamera();
                if (add != 0f)
                {
                    if (!late && vpCam != null)
                    {
                        if (fovRenderBase < 0f) fovRenderBase = vpCam.m_RenderingFieldOfView;
                        vpCam.m_RenderingFieldOfView = fovRenderBase + add;
                    }
                    if (late && cam != null)
                    {
                        if (fovCamBase < 0f) fovCamBase = cam.fieldOfView;
                        cam.fieldOfView = Mathf.Clamp(fovCamBase + add, 20f, 140f);
                    }
                    return;
                }
                if (fovRenderBase >= 0f) { vp_FPSCamera c = GameManager.GetVpFPSCamera(); if (c != null) c.m_RenderingFieldOfView = fovRenderBase; fovRenderBase = -1f; }
                if (fovCamBase >= 0f) { if (cam != null) cam.fieldOfView = fovCamBase; fovCamBase = -1f; }
            }
            catch (Exception) { }
        }

        void Stop(string reason)
        {
            if (current != null && current.dashboard != null) current.dashboard.Pause();
            startsT = 0f;
            offT = 0f;
            keyPhase = -1; keyHold = 0f;
            engine.CutStarter();
            RestoreAc();
            if (driving && Cfg.DebugLog) LoggerInstance.Msg("Driving disabled (" + reason + ").");
            if (driving && root != null) SavePosition();
            camApplied = Vector3.zero;
            driving = false;
            ThinIceRest();
            menuOpen = false;
            vel = 0f;
            DropObjects();
            engine.TurnOff();
            StartIdle(current);                      // engine left running: it is still heard from outside
            root = null;
            current = null;
            Cfg.CarNow = false;
            Cfg.BusNow = false;
            Cfg.Own = null;
            Bus.TurboStop();
        }

        // ------------------------------------------------------------------ saving the state

        static Transform RootOf(VehicleDoor door)
        {
            Transform t = door.transform;
            while (t != null)
            {
                if (t.name.StartsWith("ENCAMPMENT")) return t;
                t = t.parent;
            }
            // Some vehicles (for example the one at Breyerhouse, Mystery Lake) are not under an "ENCAMPMENT_..." object:
            // use the closest ancestor that looks like a truck, otherwise the direct parent.
            t = door.transform.parent;
            while (t != null)
            {
                if (NameLooksLikeTruck(t.name)) return t;
                t = t.parent;
            }
            return door.transform.parent;
        }

        static bool NameLooksLikeTruck(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            string n = name.ToLowerInvariant();
            return NameLooksLikeTruckOnly(n) || NameLooksLikeCar(n);
        }

        static bool NameLooksLikeTruckOnly(string lowerName)
        {
            return lowerName.Contains("cartruck") || lowerName.Contains("truck") || lowerName.Contains("pickup") || lowerName.Contains("prisonbus");
        }

        // Vehicles that must never get the engine system.
        static readonly string[] notCars = { "tractor", "trailer", "snowmobile", "cart", "carcass", "carry", "carrot", "carbon", "carpet", "cargo", "carton", "card", "care", "cartridge" };

        /// <summary>Does the name look like a passenger car (sedan, coupe, wagon, SUV, "Car...")? Cars use the same engine system as the truck.</summary>
        static bool NameLooksLikeCar(string lowerName)
        {
            if (string.IsNullOrEmpty(lowerName)) return false;
            string n = lowerName.ToLowerInvariant();
            if (NameLooksLikeTruckOnly(n)) return false;
            foreach (string bad in notCars) if (n.Contains(bad)) return false;
            return n.Contains("sedan") || n.Contains("coupe") || n.Contains("wagon") || n.Contains("suv") || n.Contains("hatch") || n.Contains("car");
        }

        // 0 = not a motorized vehicle, 1 = truck, 2 = car
        static readonly Dictionary<int, int> kindCache = new Dictionary<int, int>();
        static readonly HashSet<string> rejectedLogged = new HashSet<string>();

        static int KindOf(Transform r)
        {
            if (r == null) return 0;
            int id = r.GetInstanceID();
            int kind;
            if (kindCache.TryGetValue(id, out kind)) return kind;
            OwnCar ours = OwnCar.Of(r);
            if (ours != null && ours.trailer != null) { kindCache[id] = 0; return 0; }
            string rn = r.name.ToLowerInvariant();
            if (NameLooksLikeTruckOnly(rn)) kind = 1;
            else if (NameLooksLikeCar(rn)) kind = 2;
            else
            {
                bool hood = false, fuel = false;
                foreach (Transform t in r.GetComponentsInChildren<Transform>(true))
                {
                    string n = t.name.ToLowerInvariant();
                    if (n.Contains("hoodhinge")) hood = true;
                    else if (n.Contains("fuelcoverhinge")) fuel = true;
                    if (hood && fuel) break;
                }
                bool excluded = false;
                foreach (string bad in notCars) if (rn.Contains(bad)) { excluded = true; break; }
                if (hood && fuel) kind = 1;                                   // Breyerhouse truck (any name)
                else if (hood && !excluded && r.GetComponentInChildren<VehicleDoor>(true) != null) kind = 2;   // a car with only a hood hinge
                else kind = 0;
            }
            kindCache[id] = kind;
            if (kind == 0 && rejectedLogged.Add(r.name))
                MelonLogger.Msg("Vehicle '" + r.name + "' is not treated as a truck or car (enable 'Drive other vehicles' in Mod Options to try it anyway). If this is a car or truck, report this name.");
            else if (kind != 0 && rejectedLogged.Add("ok:" + r.name))
                MelonLogger.Msg("Vehicle '" + r.name + "' detected as a " + (kind == 1 ? "truck" : "car") + ".");
            return kind;
        }

        /// <summary>Is this a motorized vehicle (truck or car)?</summary>
        static bool IsTruckRoot(Transform r) { return KindOf(r) != 0; }
        static bool IsCarRoot(Transform r) { return KindOf(r) == 2; }

        void SavePosition()
        {
            if (root == null || current == null) return;
            SaveVeh(current);
            if (current.towed != null) SaveVeh(current.towed, false);
        }

        void SaveVeh(Veh v) { SaveVeh(v, true); }

        /// <summary>containers = false: the glovebox / trunk are not read again (the 10 s autosave while driving: nobody can
        /// change what is inside meanwhile, and reading a full trunk every 10 s made the game stutter).</summary>
        void SaveVeh(Veh v, bool containers)
        {
            if (v == null || v.root == null) return;
            v.levelSaved = v.level;
            if (v.gid != null) { SaveGarageVehicle(v, containers); return; }
            Persistence.Save(Persistence.Slot(), new Data
            {
                orig = v.orig,
                pos = v.root.position,
                rot = v.root.rotation,
                steering = v.steering,
                isRunning = v.isRunning,
                level = v.level,
                hour = v.hour,
                battery = v.battery,
                batteryCondition = v.batteryCondition,
                parts = v.parts,
                fuel = v.fuel
            });
        }

        // Every time a vehicle appears in the world (when loading the game or approaching), it puts it back where you left it,
        // with the snow, steering wheel and wheels as you left them.
        /// <summary>How often the world is searched for vehicles: often for a while after a scene loads (that is when vehicles
        /// appear), then rarely. Searching every 2 s all the time was one of the stutters (the search goes through every script of the game).</summary>
        float ScanInterval()
        {
            bool fresh = Time.realtimeSinceStartup - lastLoad < 40f;
            if (fresh) return Settings.LowResources() ? 4f : 2f;
            return Settings.LowResources() ? 45f : 15f;
        }

        void RestoreVehicles()
        {
            List<VehicleDoor> doors = FindDoors(Time.realtimeSinceStartup - lastLoad < 40f);
            if (!scanLogged && (doors.Count > 0 || Time.realtimeSinceStartup - lastLoad > 20f))
            {
                scanLogged = true;
                LoggerInstance.Msg("[Vehicles] scan in scene '" + Scene() + "': " + doors.Count + " vehicle doors found.");
            }
            foreach (VehicleDoor d in doors)
            {
                if (d == null) continue;
                Transform r = RootOf(d);
                if (r != null) RestoreOne(r, d);
            }
        }

        bool scanLogged;

        static bool doorsReported;

        /// <summary>
        /// All the vehicle doors in the loaded scenes. FindObjectsOfType is used first; mods that filter it (e.g. SeamlessInteriors) can make it
        /// return nothing, so FindObjectsOfTypeAll (only objects that live in a loaded scene, not prefabs) is added as a second source.
        /// </summary>
        static readonly List<VehicleDoor> doorsFound = new List<VehicleDoor>();
        static readonly HashSet<int> doorIds = new HashSet<int>();
        static bool fallbackUseful;            // the second search found doors the first one did not (another mod filters it)

        /// <summary>full = also the slow second search (only while a scene is fresh, or always if it ever found something more).</summary>
        static List<VehicleDoor> FindDoors(bool full = true)
        {
            var res = doorsFound;
            var ids = doorIds;
            res.Clear(); ids.Clear();
            int normal = 0;
            try
            {
                foreach (VehicleDoor d in UnityEngine.Object.FindObjectsOfType<VehicleDoor>())
                    if (d != null && ids.Add(d.GetInstanceID())) { res.Add(d); normal++; }
            }
            catch (Exception) { }
            if (full || fallbackUseful || normal == 0)
            try
            {
                foreach (VehicleDoor d in Resources.FindObjectsOfTypeAll<VehicleDoor>())
                {
                    if (d == null || d.gameObject == null) continue;
                    UnityEngine.SceneManagement.Scene sc = d.gameObject.scene;
                    if (!sc.IsValid() || !sc.isLoaded) continue;           // prefabs and assets are left out
                    if (!d.gameObject.activeInHierarchy) continue;
                    if (ids.Add(d.GetInstanceID())) res.Add(d);
                }
            }
            catch (Exception) { }
            if (res.Count > normal) fallbackUseful = true;
            if (res.Count > normal && !doorsReported)
            {
                doorsReported = true;
                MelonLoader.MelonLogger.Msg("[Vehicles] FindObjectsOfType found " + normal + " vehicle doors, the fallback search found " + (res.Count - normal) + " more (another mod is probably filtering the search).");
            }
            return res;
        }

        bool RestoreOne(Transform r, VehicleDoor d)
        {
            if (!seen.Add(r.GetInstanceID())) return false;

            Data dat0 = Persistence.Find(Persistence.Slot(), r.position);
            if (dat0 != null && dat0.stored) { r.gameObject.SetActive(false); return true; }   // it is in the garage
            if (IsTruckRoot(r) && !Bus.Is(r)) Garage.CacheTemplate(r);     // pristine copy, to be able to build it in other regions (not the bus yet)

            Veh v = GetVeh(r);
            CreateHood(v);
            Data dat = Persistence.Find(Persistence.Slot(), v.orig);
            if (dat == null) return true;

            r.SetPositionAndRotation(dat.pos, dat.rot);
            if (v.isRunning) StartIdle(v);           // it was left running: the engine is heard again
            if (v.level < 0.999f) Snow.Apply(r, v.level);
            if (Mathf.Abs(dat.steering) > 0.5f) PrepareBody(v, d);   // so the wheels stay turned even if nobody sits down
            if (Cfg.DebugLog) LoggerInstance.Msg("Vehicle '" + r.name + "' put back where you left it: " + dat.pos + ", steering wheel " + dat.steering.ToString("0") + "°");

            return true;
        }

        // ---- loading a saved game while inside a vehicle
        // The game seats you "silently" in a vehicle on load, but doesn't know we moved it and the camera ends up wrong.
        // You are taken out with the game's normal exit and left next to the door.
        class Job
        {
            public VehicleDoor door;
            public Transform root;
            public float t;
            public bool exited;
            public float wait;
        }
        Job job;
        float lastLoad = -100f;
        readonly HashSet<string> toldScenes = new HashSet<string>();       // the scenes that MelonLoader said are loaded
        float enteringT = -100f;

        public override void OnSceneWasInitialized(int buildIndex, string sceneName)
        {
            if (Cfg.Enabled.Value) CamperSceneInitialized(sceneName);
        }

        public override void OnSceneWasLoaded(int buildIndex, string sceneName)
        {
            lastLoad = Time.realtimeSinceStartup;
            Persistence.SceneLoaded(sceneName);
            DevScene(sceneName);
            CamperSceneLoaded();
            Bus.SceneLoaded();
            scanLogged = false;
            ClearIdle();
            cleaning = null;
            PartItems.ResetExamine();
            PartItems.SceneLoaded();
            Blur.SceneLoaded();
            if (sceneName == "Empty") toldScenes.Clear();        // (the game goes through it between two places)
            toldScenes.Add(sceneName);                           // 'live' is not emptied: a vehicle that still stands must not be built again
            Trunk.Reset();
            Radio.Reset();
            confirmStore = false;
            garageMenu = false;
        }

        void StartExit(VehicleDoor door)
        {
            Transform r = RootOf(door);
            if (r == null) { Begin(door); return; }
            RestoreOne(r, door);      // so the vehicle is already where you left it
            job = new Job { door = door, root = r };
            LoggerInstance.Msg("The game seated you in '" + r.name + "' on load: leaving you next to the door.");
        }

        void ProcessJob()
        {
            if (job == null) return;
            job.t += Time.unscaledDeltaTime;
            if (job.door == null || job.root == null) { job = null; return; }
            if (job.t < 0.7f) return;                                      // let the game finish seating you

            PlayerInVehicle pv = GameManager.GetPlayerInVehicle();
            bool inside = pv != null && pv.IsInside();
            bool busy = pv != null && (pv.IsEntering() || pv.IsTransitioning);

            if (inside && !busy && !job.exited)
            {
                job.exited = true;
                job.wait = 0f;
                try { pv.ExitVehicle(job.door); LoggerInstance.Msg("Taking the player out of the vehicle (door '" + job.door.name + "')."); }
                catch (Exception e) { LoggerInstance.Warning("Could not take the player out using the game: " + e.Message); }
                return;
            }

            if (job.exited)
            {
                job.wait += Time.unscaledDeltaTime;
                if ((inside || busy) && job.wait < 6f) return;        // wait for the game's exit to finish
            }

            vp_FPSPlayer fps = GameManager.GetVpFPSPlayer();
            vp_FPSController c = fps != null ? fps.GetComponent<vp_FPSController>() : null;
            if (c != null)
            {
                Vector3 dest = job.door.m_ExitPoint != null ? job.door.m_ExitPoint.transform.position : job.door.transform.position + Vector3.up;
                c.SetPosition(dest);
                LoggerInstance.Msg("Player left next to '" + job.root.name + "': " + dest + (inside ? " (the game still had them inside)" : ""));
            }
            job = null;
        }

        // ------------------------------------------------------------------ loose objects (things inside and around)

        // Finds the objects in the world (dropped inventory items, boxes) that are on or inside the vehicle.
        void CaptureObjects(Vector3 fwd)
        {
            carried.Clear();
            bodiesFixed.Clear();
            Vector3 rgt = Vector3.Cross(Vector3.up, fwd);
            float middleLength = Cfg.F(Cfg.Length, Cfg.CarLength) * 0.5f + Cfg.MarginObjects.Value;
            float middleWidth = Cfg.F(Cfg.Width, Cfg.CarWidth) * 0.5f + Cfg.MarginObjects.Value;

            foreach (GearItem g in UnityEngine.Object.FindObjectsOfType<GearItem>())
                if (g != null) TryCarry(g.transform, fwd, rgt, middleLength, middleWidth);
            foreach (Container c in UnityEngine.Object.FindObjectsOfType<Container>())
                if (c != null) TryCarry(c.transform, fwd, rgt, middleLength, middleWidth);

            if (Cfg.DebugLog) LoggerInstance.Msg("Objects traveling with the truck: " + carried.Count);
        }

        void TryCarry(Transform t, Vector3 fwd, Vector3 rgt, float middleLength, float middleWidth)
        {
            if (t.IsChildOf(root) || OnTrailer(t)) return;                   // the children already move on their own; a trailer goes by its ball or stays
            if (playerRoot != null && t.IsChildOf(playerRoot)) return;
            if (!t.gameObject.activeInHierarchy) return;

            Vector3 d = t.position - root.position;
            if (Mathf.Abs(Vector3.Dot(d, fwd)) > middleLength) return;
            if (Mathf.Abs(Vector3.Dot(d, rgt)) > middleWidth) return;
            if (d.y < -0.7f || d.y > 3.5f) return;

            carried.Add(t);
            Rigidbody rb = t.GetComponent<Rigidbody>();
            if (rb != null && !rb.isKinematic)
            {
                rb.isKinematic = true;     // so physics doesn't fight it while it travels
                bodiesFixed.Add(rb);
            }
        }

        void DropObjects()
        {
            foreach (Rigidbody rb in bodiesFixed)
                if (rb != null) rb.isKinematic = false;
            bodiesFixed.Clear();
            carried.Clear();
        }

        // ------------------------------------------------------------------ driving

        static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude < 0.0001f ? Vector3.forward : v.normalized;
        }

        Vector3 camApplied;
        Vector3 OffsetWorld(Vector3 o)
        {
            Vector3 rgt = Vector3.Cross(Vector3.up, fwdLocal);
            return root.TransformDirection(rgt * o.x + Vector3.up * o.y + fwdLocal * o.z);
        }

        void Drive(float dt)
        {
            if (root == null || current == null || dt <= 0f) return;

            bool withoutBat = current.Broken;
            bool on = current.isRunning && !withoutBat && !current.WithoutFuel;
            // top speed in the last gear (the user): car 100 km/h on the road (the end of the speedometer), pickup 85, bus 70 (at 4000 rpm),
            // the "top speed" options of the file scale them (70 = these values). The mod's own vehicles: what their panel in Mod Options says, as it is
            float vGear = current.own != null ? Settings.Tune(current.Kind).topSpeed / 3.6f
                        : (current.isCar ? 100f : current.isBus ? 70f : 85f) * (current.isCar ? Cfg.CarVelMaxKmh.Value : Cfg.VelMaxKmh.Value) / 70f / 3.6f;
            // the option "Car speed on the road": what it says out of the box, 1.3, gives the speeds above. It sets the gearing itself, so that
            // the revs go with the speed (with the gearbox it did nothing on the road and only made the car slower off it)
            if (current.isCar && current.own == null) vGear *= Settings.CarRoadBoost() / 1.3f;
            if (current.towed != null) vGear *= TowSpeed;
            float vmax = current.isBus ? Mathf.Min(vGear, Cfg.F(Cfg.VelMaxKmh, Cfg.CarVelMaxKmh) / 3.6f) : vGear;   // the bus: less without its turbo
            float vback = Cfg.F(Cfg.VelBackKmh, Cfg.CarVelBackKmh) / 3.6f;
            if (current.isCar && current.own == null)
            {
                // the game's cars: full speed on the road, slower anywhere else. Trucks keep their speed everywhere, and so do the mod's own vehicles: they
                // reach what their panel says (the user), and many roads are painted on the terrain (Milton's streets), where nothing tells them from the snow
                surfMul = Mathf.MoveTowards(surfMul, OnRoad() ? Settings.CarRoadBoost() : Settings.CarOffroad(), 0.35f * dt);
                vmax *= surfMul / Settings.CarRoadBoost();
                vback *= Mathf.Min(1f, surfMul);
            }
            else surfMul = 1f;
            bool blocksEntry = menuOpen || Radio.menu || (current.dashboard != null && current.dashboard.inAdjust);
            bool accel = !blocksEntry && on && Keys.Held(Cfg.Key(Cfg.TAccelerate, KeyCode.W));
            bool brakes = !blocksEntry && Keys.Held(Cfg.Key(Cfg.TBrake, KeyCode.S));
            bool hand = !blocksEntry && Keys.Held(Cfg.Key(Cfg.TBrakeHand, KeyCode.Space));
            float turn = blocksEntry ? 0f : (Keys.Held(Cfg.Key(Cfg.TRight, KeyCode.D)) ? 1f : 0f) - (Keys.Held(Cfg.Key(Cfg.TLeft, KeyCode.A)) ? 1f : 0f);
            if (current.isBus) Bus.TurboTick(current, accel && !brakes, on, vel, vmax, dt);   // the 6-cylinder's turbo: spool, boost, whistle

            // ---- speed: the gearbox (Gearbox.cs) gives each gear its top speed and its pull; uphill the low gears climb what the
            //      high ones can't. Manual (arrow up / down) or automatic. With the engine off there is only inertia and brakes.
            //      Top speed in the last gear: car (on the road) > pickup > bus.
            gearbox.Bind(current, current.Box);
            gearbox.force = current.Strength * (current.towed != null ? TowForce : 1f); gearbox.slack = !current.Drives;
            if (!blocksEntry && !gearbox.auto)
            {
                string why = null;
                if (Keys.Down(Settings.KeyGearUp())) why = gearbox.ShiftUp(vel);
                if (Keys.Down(Settings.KeyGearDown())) why = gearbox.ShiftDown(vel);
                if (why != null) Notice(why);
            }
            bool wKey = !blocksEntry && Keys.Held(Cfg.Key(Cfg.TAccelerate, KeyCode.W));
            bool braking;
            vel = gearbox.Step(vel, on, wKey, brakes, Cfg.F(Cfg.Acceleration, Cfg.CarAcceleration), Cfg.F(Cfg.Braking, Cfg.CarBraking),
                               Cfg.F(Cfg.Drag, Cfg.CarDrag) * (current.Sled ? 2f : 1f), vGear, vback, SlopeForward(), Settings.HillPenalty(), dt, out braking);    // a track holds back more than wheels
            if (hand) vel = Mathf.MoveTowards(vel, 0f, Cfg.F(Cfg.BrakeHand, Cfg.CarBrakeHand) * dt);
            vel = Mathf.Clamp(vel, -vback, vmax);
            if (withoutBat) vel = 0f;                      // without battery it doesn't move
            Consume(dt, on);
            DrainBattery(dt);
            WearParts(dt, on);

            // ---- steering wheel: follows the A/D keys. It returns to center on its own only while the vehicle is moving: standing still,
            //      and after getting out, it stays where you left it, and so do the front wheels.
            float limit = Mathf.Max(Cfg.SteeringDegrees.Value, 1f);
            float pace = limit / 0.7f * Settings.Tune(current.Kind).steeringSpeed;
            if (turn != 0f)
                current.steering = Mathf.MoveTowards(current.steering, turn * limit, pace * dt);
            else if (on && Mathf.Abs(vel) > 0.2f)
                current.steering = Mathf.MoveTowards(current.steering, 0f, pace * 0.8f * Mathf.Max(0.35f, Mathf.Clamp01(Mathf.Abs(vel) / 5f)) * dt);
            current.steering = Mathf.Clamp(current.steering, -limit, limit);
            if (current.body != null) current.body.Apply(current.steering);
            float dirVol = current.steering / limit;

            // ---- steering: turns more the faster it goes, and little at low speed; reversed when backing up
            float factor = Mathf.Clamp01(Mathf.Abs(vel) / 3f) * Mathf.Sign(vel);
            float smoothing = Mathf.Lerp(1f, 0.45f, Mathf.Clamp01(Mathf.Abs(vel) / Mathf.Max(vmax, 1f)));
            float dy = dirVol * Cfg.F(Cfg.TurnMax, Cfg.CarTurnMax) * factor * smoothing * dt;

            accelCurrent = gearbox.throttle;
            if (on) engine.Drive(current, gearbox, dt); else engine.ShutDown();
            engine.Tires(current, air ? 0f : Mathf.Clamp01(Mathf.Abs(vel) / Mathf.Max(vmax, 1f)), dt);

            // ---- 1.8.16: the physics (ground, suspension, collisions) wake up when the engine starts, not when you sit down.
            //      With the engine off, once the vehicle has stopped and settled, they go back to sleep (and cost nothing).
            if (on) { physicsOn = true; restT = 0f; }
            else if (physicsOn && Mathf.Abs(vel) < 0.05f && !air && velV == 0f && withoutGroundT == 0f)
            {
                restT += dt;
                if (restT > 1.5f) { physicsOn = false; susOn = false; restT = 0f; }
            }
            else restT = 0f;
            if (!physicsOn) { vel = 0f; dy = 0f; }

            Vector3 pos = root.position;
            Vector3 fwd = Flat(root.TransformDirection(fwdLocal));
            Vector3 half = Quaternion.AngleAxis(dy * 0.5f, Vector3.up) * fwd;
            Vector3 step = half * (vel * dt);

            if (physicsOn) RunOver(pos, fwd, dt);

            // ---- thin ice: the vehicle brakes by itself and stops before it
            if (physicsOn && Mathf.Abs(vel) > 0.01f)
            {
                float speed = Math.Abs(vel), most = IceSpeed(pos, vel > 0f ? half : -half, speed);
                if (most < speed)
                {
                    vel = vel > 0f ? most : -most;
                    step = half * (vel * dt);
                    if (most <= 0f) dy = 0f;
                }
            }

            // ---- region transitions: the vehicle cannot cross them (the game would take the player and leave it behind)
            if (physicsOn && Mathf.Abs(vel) > 0.01f && BorderAhead(pos, vel > 0f ? half : -half, step))
            {
                vel = 0f;
                step = Vector3.zero;
                dy = 0f;
            }

            // ---- collision: a box projected toward where it is heading
            if (physicsOn && Mathf.Abs(vel) > 0.01f)
            {
                Vector3 dir = vel > 0f ? half : -half;
                if (Blocked(pos, fwd, dir, Mathf.Abs(vel * dt) + Beyond(vel > 0f)) || TowBlocked(pos + step, dy))
                {
                    if (Cfg.DebugLog && Mathf.Abs(vel) > 3f) LoggerInstance.Msg("Collision at " + (vel * 3.6f).ToString("0") + " km/h.");
                    vel = -vel * 0.1f;
                    step = Vector3.zero;
                    dy = 0f;
                }
            }

            Vector3 newPos = pos + step;
            Vector3 newFwd = Quaternion.AngleAxis(dy, Vector3.up) * fwd;
            Quaternion rot = Quaternion.AngleAxis(dy, Vector3.up) * root.rotation;
            if (physicsOn && Mathf.Abs(vel) > 0.01f && PushOut(ref newPos, newFwd, vel > 0f ? half : -half)) vel = 0f;

            // ---- terrain: 4 points (like wheels) to adjust height and tilt (asleep while the vehicle is parked with the engine off)
            if (physicsOn) {
            float L = Cfg.Own != null ? Cfg.Own.halfBase : Cfg.F(Cfg.Length, Cfg.CarLength) * 0.4f, A = Cfg.F(Cfg.Width, Cfg.CarWidth) * 0.5f;
            Vector3 rgt = Vector3.Cross(Vector3.up, newFwd);
            Vector3 pFD, pFI, pTD, pTI;
            // how high each wheel is now, from the way the body leans: what is far above a wheel is a roof it goes under, not its ground
            Vector3 f3 = root.TransformDirection(fwdLocal), r3 = root.up;
            float sf = L * Climb(f3.x, f3.y, f3.z), sr = A * Climb(r3.y * f3.z - r3.z * f3.y, r3.z * f3.x - r3.x * f3.z, r3.x * f3.y - r3.y * f3.x), top = pos.y + WheelStep + Math.Abs(vel * dt);
            bool ok = Ground(newPos + newFwd * L + rgt * A, pos.y, top + sf + sr, out pFD)
                    & Ground(newPos + newFwd * L - rgt * A, pos.y, top + sf - sr, out pFI)
                    & Ground(newPos - newFwd * L + rgt * A, pos.y, top - sf + sr, out pTD)
                    & Ground(newPos - newFwd * L - rgt * A, pos.y, top - sf - sr, out pTI);
            if (ok)
            {
                withoutGroundT = 0f;
                if (current.own != null && current.own.sink > 0f) { float s = current.own.sink; pFD.y -= s; pFI.y -= s; pTD.y -= s; pTI.y -= s; }
                float h = (pFD.y + pFI.y + pTD.y + pTI.y) * 0.25f;
                Vector3 n = Vector3.Cross(pFI - pTD, pFD - pTI);
                if (n.y < 0f) n = -n;
                n.Normalize();
                normalSmooth = Vector3.Slerp(normalSmooth, n, 1f - Mathf.Exp(-8f * dt));
                Quaternion tilt = Quaternion.FromToRotation(rot * Vector3.up, normalSmooth);
                rot = tilt * rot;
                float diff = h - newPos.y;
                if (diff > 1.5f) { newPos.y = h; velV = 0f; susOn = false; air = false; }        // ground well above: climb onto it
                else if (air || (Settings.Suspension() && Launches(newPos.y, h, dt)))
                {
                    // off the ground over a crest: it keeps the speed it was rising with and flies until it lands
                    if (!air) { air = true; velV = LiftOff(); susOn = false; }
                    velV = Mathf.Max(velV - AirG * dt, -60f);
                    newPos.y += velV * dt;
                    if (newPos.y <= h) { newPos.y = h; susLand = velV; velV = 0f; air = false; }   // lands: the springs take the blow
                }
                else if (diff >= -0.35f)
                {
                    if (Settings.Suspension()) Suspend(ref newPos, ref rot, newFwd, rgt, h, pFD, pFI, pTD, pTI, L, A, dy, dt);
                    else newPos.y = Mathf.Lerp(newPos.y, h, 1f - Mathf.Exp(-15f * dt));   // on the ground: follow it
                    velV = 0f;
                    goodT += dt;
                    if (goodT > 1f) { goodT = 0f; lastGood = newPos; lastRotGood = rot; hasGood = true; }
                }
                else
                {
                    // ground clearly below (cliff, ramp): gravity, until it touches down
                    velV = Mathf.Max(velV - 20f * dt, -60f);
                    newPos.y += velV * dt;
                    susOn = false;
                    if (newPos.y <= h) { newPos.y = h; susLand = velV; velV = 0f; }      // touched down: the suspension takes the blow
                }
            }
            else
            {
                // no ground found (even far below): it falls; if it goes on for a few seconds, the truck is put back at its last safe spot
                withoutGroundT += dt;
                susOn = false; air = false;
                if (withoutGroundT > 0.5f)
                {
                    velV = Mathf.Max(velV - 20f * dt, -60f);
                    newPos.y += velV * dt;
                }
                if (withoutGroundT > 4f && hasGood)
                {
                    newPos = lastGood;
                    rot = lastRotGood;
                    vel = 0f; velV = 0f; withoutGroundT = 0f;
                    Notice(global::WorkingVehicles.L.T("Vehículo recuperado: había caído del mapa", "Vehicle recovered: it had fallen through the map"));
                }
            }
            }

            // ---- apply and drag the player along with the truck
            Vector3 before = dummyCam.position;
            Vector3 dummyFwdBefore = Flat(dummyCam.forward);
            Vector3 posOld = root.position;
            Quaternion rotOld = root.rotation;
            root.SetPositionAndRotation(newPos, rot);
            if (current.body != null) current.body.Roll(Vector3.Dot(newPos - posOld, newFwd));
            bodyVy = dt > 1e-4f ? Mathf.Clamp((newPos.y - posOld.y) / dt, -60f, 20f) : 0f;
            if (physicsOn && current.towed != null) Tow(current.towed, current, dt, turn != 0f);

            if (carried.Count > 0)
            {
                Quaternion dq = rot * Quaternion.Inverse(rotOld);
                foreach (Transform o in carried)
                {
                    if (o == null) continue;
                    o.SetPositionAndRotation(newPos + dq * (o.position - posOld), dq * o.rotation);
                }
            }

            saveT += dt;
            if (saveT > 10f) { saveT = 0f; if (root != null && current != null) { SaveVeh(current, false); if (current.towed != null) SaveVeh(current.towed, false); } }
            Vector3 delta = dummyCam.position - before;

            // Camera adjustment inside the truck (Mod Options): the player is offset from the seat and turns with the truck.
            Vector3 offM = current.isTruck ? OffsetWorld(Settings.Tune(current.Kind).camera) : Vector3.zero;
            Vector3 move = delta + (offM - camApplied);
            camApplied = offM;
            if (move.sqrMagnitude > 0f)
                ctrl.SetPosition(ctrl.transform.position + move);

            // REAL rotation of the seat (including what the terrain tilt adds), so the view doesn't drift.
            float dyView = Vector3.SignedAngle(dummyFwdBefore, Flat(dummyCam.forward), Vector3.up);
            if (Mathf.Abs(dyView) > 0.0001f || Mathf.Abs(dy) > 0.0001f)
            {
                vpCam.AddToYaw(Cfg.InvertTurnView.Value ? -dyView : dyView);
                if (Cfg.CorrectLimitView.Value && inVeh != null)
                    vpCam.SetYawLimit(dummyCam.rotation, inVeh.m_YawLimitDegrees);
            }

            if (Cfg.DebugLog)
            {
                logT += dt;
                if (logT > 2f && Mathf.Abs(vel) > 0.2f)
                {
                    logT = 0f;
                    LoggerInstance.Msg("vel " + (vel * 3.6f).ToString("0") + " km/h | pos " + newPos);
                }
            }
        }

        // ------------------------------------------------------------------ physics

        // one buffer for every physics query of the driving (nothing is allocated each frame)
        static readonly Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<RaycastHit> hitBuf = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<RaycastHit>(32);
        // what each collider is, worked out once (looking up its parents for every hit of every ray, every frame, was slow)
        readonly Dictionary<int, byte> ownCache = new Dictionary<int, byte>();
        Transform ownRoot;

        bool Own(Collider c)
        {
            Transform tow = TowRoot;
            if (root != ownRoot || !ReferenceEquals(tow, ownTow)) { ownCache.Clear(); ownRoot = root; ownTow = tow; }
            int id = c.GetInstanceID();
            byte k;
            if (!ownCache.TryGetValue(id, out k))
            {
                Transform t = c.transform;
                // the vehicle itself, the player, and loose things (dropped inventory, boxes: it carries them or ignores them)
                if ((root != null && t.IsChildOf(root)) || (playerRoot != null && t.IsChildOf(playerRoot)) || (tow != null && t.IsChildOf(tow))
                    || c.GetComponentInParent<GearItem>() != null || c.GetComponentInParent<Container>() != null) k = 1;
                else if (c.GetComponentInParent<BaseAi>() != null) k = 2;
                else k = 0;
                if (ownCache.Count > 4096) ownCache.Clear();
                ownCache[id] = k;
            }
            if (k == 1) return true;
            // at speed, animals do not stop the vehicle: they are run over (RunOver)
            if (k == 2) return Settings.RunOver() && Mathf.Abs(vel) >= RunOverMin;
            return false;
        }

        bool Blocked(Vector3 pos, Vector3 fwd, Vector3 dir, float dist)
        {
            float height = Cfg.F(Cfg.Height, Cfg.CarHeight);
            // the box leans with the vehicle (on a slope it goes along the road instead of digging into it)
            Vector3 up = root != null ? root.up : Vector3.up;
            if (up.y < 0.5f) up = Vector3.up;
            Vector3 f3 = Vector3.ProjectOnPlane(fwd, up);
            f3 = f3.sqrMagnitude > 1e-4f ? f3.normalized : fwd;
            Vector3 d3 = Vector3.ProjectOnPlane(dir, up);
            d3 = d3.sqrMagnitude > 1e-4f ? d3.normalized : dir;
            Vector3 center = pos + up * (0.45f + height * 0.5f);
            Vector3 half = new Vector3(Cfg.F(Cfg.Width, Cfg.CarWidth) * 0.5f, height * 0.5f, Cfg.F(Cfg.Length, Cfg.CarLength) * 0.5f);
            Quaternion orient = Quaternion.LookRotation(f3, up);

            int n = Physics.BoxCastNonAlloc(center, half, d3, hitBuf, orient, dist + 0.05f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                if (Stops(hitBuf[i], pos, up, d3)) return true;
            }
            return false;
        }

        const float WheelStep = 0.9f;          // the highest thing a wheel gets onto (m)

        /// <summary>How much a direction rises for each metre it goes ahead.</summary>
        static float Climb(float x, float y, float z) { return Math.Max(-1.5f, Math.Min(1.5f, y / Math.Max(0.2f, (float)Math.Sqrt(x * x + z * z)))); }

        /// <summary>How much farther than its collision box the body of the game's own pickups and cars goes (the box is short: their nose went half a meter into the walls).</summary>
        float Beyond(bool ahead)
        {
            if (current.isBus || current.own != null) return 0f;
            float end = current.isCar ? (ahead ? 2.88f : 2.60f) : (ahead ? 2.88f : 2.84f);
            return Math.Max(0f, Math.Min(0.7f, end - Cfg.F(Cfg.Length, Cfg.CarLength) * 0.5f));
        }

        static BoxCollider feeler;                     // the vehicle's box, only to measure with: it is nowhere in the world
        static readonly Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<Collider> pushBuf = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<Collider>(24);
        const float PushLow = 0.8f;                    // what is lower than this may be the ground it goes over

        /// <summary>
        /// Turning takes the nose and the tail sideways, where the box ahead does not look, and a box that already touches something finds
        /// nothing else of it: the vehicle got into fences, walls and rocks and went through them. Whatever is inside the vehicle (from the
        /// height of its lamps up) pushes it out, only sideways. True if that is against the way it goes.
        /// </summary>
        bool PushOut(ref Vector3 pos, Vector3 fwd, Vector3 dir)
        {
            Vector3 up = root.up;
            if (up.y < 0.5f) up = Vector3.up;
            float high = 0.45f + Cfg.F(Cfg.Height, Cfg.CarHeight), hy = (high - PushLow) * 0.5f;
            if (hy < 0.1f) return false;
            var half = new Vector3(Cfg.F(Cfg.Width, Cfg.CarWidth) * 0.5f, hy, Cfg.F(Cfg.Length, Cfg.CarLength) * 0.5f);
            Quaternion q = Quaternion.LookRotation(Vector3.ProjectOnPlane(fwd, up), up);
            bool against = false;
            for (int pass = 0; pass < 2; pass++)
            {
                Vector3 at = pos + up * (PushLow + hy);
                int n = Physics.OverlapBoxNonAlloc(at, half, pushBuf, q, ~0, QueryTriggerInteraction.Ignore);
                float deep = 0.01f, px = 0f, pz = 0f;
                Collider by = null;
                for (int i = 0; i < n; i++)
                {
                    Collider c = pushBuf[i];
                    if (c == null || c.gameObject.layer == 8 || Own(c) || ownCache[c.GetInstanceID()] != 0 || c.name.StartsWith("Terrain")) continue;
                    if (feeler == null)
                    {
                        var g = new GameObject("WV_Feeler") { layer = 2 };
                        g.transform.position = new Vector3(0f, -9000f, 0f);
                        feeler = g.AddComponent<BoxCollider>();
                        feeler.isTrigger = true;
                    }
                    feeler.size = half * 2f;
                    Transform t = c.transform;
                    Vector3 d; float m;
                    if (!Physics.ComputePenetration(feeler, at, q, c, t.position, t.rotation, out d, out m)) continue;
                    float flat = (float)Math.Sqrt(d.x * d.x + d.z * d.z);
                    if (m <= deep || flat < 0.75f) continue;                  // (pushed up or down: it stands on it, or goes under it)
                    deep = m; px = d.x / flat; pz = d.z / flat; by = c;
                }
                if (by == null) break;
                float far = Math.Min(deep, 0.25f);
                pos.x += px * far; pos.z += pz * far;
                if (px * dir.x + pz * dir.z < -0.6f) { against = true; LogBlock(by, pos, new Vector3(px, 0f, pz), PushLow); stopCol = by; }
            }
            return against;
        }

        Collider stopCol;                              // the last thing that stopped it

        /// <summary>Is what a box found on its way something that stops it? pos and up: of what the box goes ahead of (the vehicle or its trailer).</summary>
        bool Stops(RaycastHit h, Vector3 pos, Vector3 up, Vector3 dir)
        {
            Collider c = h.collider;
            if (c == null || Own(c)) return false;
            if (h.distance <= 0f) return false;                          // was already touching (for example the snow under the wheels)
            float above = Vector3.Dot(h.point - pos, up);
            if (above < 0.4f) return false;                              // low edges (snow, curbs)
            if (above < WheelStep || c.gameObject.layer == 8)            // (higher up it is never the ground: a low roof was taken for a piece of road, and the vehicle ended on top of the house)
            {
                if (h.normal.y >= Cfg.NormalGround.Value) return false;   // it is the ground / a slope that can be climbed
                if (h.normal.y >= 0.4f && above < WheelStep && (c.gameObject.layer == 8 || c.name.StartsWith("Terrain"))) return false;   // a mound of terrain / snow: the wheels go over it
                if (SurfaceEdge(c, h.point, dir)) return false;          // the edge of a piece of road: it is ground
            }
            LogBlock(c, h.point, h.normal, Vector3.Dot(h.point - pos, up));
            stopCol = c;
            return true;
        }

        /// <summary>
        /// Roads are separate objects laid in pieces over the terrain. Where two pieces meet, or where the road bends over a crest, the
        /// box touches an EDGE of the mesh, and the physics engine then reports a sideways normal, as if it were a wall: the vehicle stopped
        /// dead at those spots. The face right under the contact is checked: if it is ground at that same height, it was only an edge.
        /// </summary>
        static bool SurfaceEdge(Collider c, Vector3 p, Vector3 dir)
        {
            RaycastHit g;
            Vector3 s = p - dir * 0.05f + Vector3.up * 0.3f;
            if (!c.Raycast(new Ray(s, Vector3.down), out g, 0.6f)) return false;
            return g.normal.y >= Cfg.NormalGround.Value && Mathf.Abs(g.point.y - p.y) < 0.15f;
        }

        readonly HashSet<int> blockLogged = new HashSet<int>();

        /// <summary>What stopped the vehicle (once per object, only at speed): so reports from players say where and what.</summary>
        void LogBlock(Collider c, Vector3 point, Vector3 normal, float above)
        {
            if (Mathf.Abs(vel) < 2f || blockLogged.Count >= 40 || !blockLogged.Add(c.GetInstanceID())) return;
            try
            {
                LoggerInstance.Msg("[Collision] stopped by '" + c.name + "' (of '" + c.transform.root.name + "', layer " + c.gameObject.layer + ", " + c.GetType().Name + ") at "
                    + point.ToString("F1") + " in '" + Scene() + "', normal " + normal.ToString("F2") + ", " + above.ToString("F2") + " m above the wheels, "
                    + (Mathf.Abs(vel) * 3.6f).ToString("0") + " km/h");
            }
            catch (Exception) { }
        }

        // ------------------------------------------------------------------ suspension (only while driving: nothing runs for parked vehicles)

        bool susOn;
        bool air;                 // flying after a crest (suspension on)
        float bodyVy;             // how fast the body moved up / down last frame (m/s)
        const float AirG = 14f;   // gravity in the air (a bit more than real: the vehicle feels heavy)

        /// <summary>
        /// How fast it goes up when it leaves the ground. The driving moves it over the map at its speed however steep the ground is, so on
        /// a very steep slope it rose faster than it was going, and flew over rocks and houses.
        /// </summary>
        float LiftOff() { return Math.Min(bodyVy, Math.Abs(vel) * 0.5f); }

        /// <summary>
        /// Does the vehicle leave the ground? When it was rising fast (a mound, a crest taken at speed) and the ground under it now drops
        /// away faster than it can fall, it flies instead of being glued to the ground.
        /// </summary>
        bool Launches(float y, float h, float dt)
        {
            if (bodyVy < 1.2f || Mathf.Abs(vel) < 6f) return false;
            float travel = current != null && current.isCar ? 0.08f : 0.16f;
            float next = y + LiftOff() * dt - 0.5f * AirG * dt * dt;
            return next > h + travel;
        }
        float susY, susYV, susP, susPV, susR, susRV;              // body height and its speed, pitch and roll (degrees) and their speeds
        float susHPrev, susPGPrev, susRGPrev;                     // ground under the body last frame
        float susVelPrev, susAcc, susLat, susLand;

        /// <summary>
        /// The body hangs from springs over the four wheels: it follows the ground through them instead of sticking to it. The truck has
        /// soft springs and long travel (it floats over bumps); the car is stiff with short travel (it feels every bump and hits the stops
        /// sooner). The body also dives when braking, squats when accelerating and leans out in turns. Only arithmetic on the same four
        /// ground points the vehicle already used: no extra physics queries.
        /// </summary>
        void Suspend(ref Vector3 newPos, ref Quaternion rot, Vector3 f, Vector3 r, float h, Vector3 pFD, Vector3 pFI, Vector3 pTD, Vector3 pTI, float L, float A, float dy, float dt)
        {
            bool car = current.isCar;
            float w = car ? 11f : 6.5f;                 // natural frequency (rad/s): car ~1.8 Hz, truck ~1 Hz
            float z = car ? 0.35f : 0.45f;              // damping
            float travel = car ? 0.08f : 0.16f;         // metres up / down before the bump stops
            float travelAng = car ? 2.5f : 4.5f;        // degrees of pitch / roll the springs allow

            float gF = (pFD.y + pFI.y) * 0.5f, gR = (pTD.y + pTI.y) * 0.5f;
            float gRt = (pFD.y + pTD.y) * 0.5f, gLf = (pFI.y + pTI.y) * 0.5f;
            float pitchG = Mathf.Atan2(gF - gR, 2f * L) * Mathf.Rad2Deg;
            float rollG = Mathf.Atan2(gRt - gLf, 2f * A) * Mathf.Rad2Deg;

            // weight transfer: braking dives the nose, accelerating squats it, turning leans the body out of the curve
            float k = 1f - Mathf.Exp(-6f * dt);
            susAcc = Mathf.Lerp(susAcc, Mathf.Clamp((vel - susVelPrev) / dt, -12f, 12f), k);
            susVelPrev = vel;
            susLat = Mathf.Lerp(susLat, Mathf.Clamp(vel * (dy / dt) * Mathf.Deg2Rad, -8f, 8f), k);
            float pitchT = pitchG + Mathf.Clamp(susAcc * (car ? 0.15f : 0.3f), -travelAng, travelAng);
            float rollT = rollG + Mathf.Clamp(susLat * (car ? 0.22f : 0.5f), -travelAng, travelAng);

            if (!susOn)
            {
                susOn = true;
                susY = h; susP = pitchG; susR = rollG;
                susYV = susLand * 0.35f; susPV = 0f; susRV = 0f; susLand = 0f;
                susHPrev = h; susPGPrev = pitchG; susRGPrev = rollG;
            }
            // the damper works on the speed of the ground under the wheels: on a steady slope the body does not lag behind,
            // a sudden bump goes into the body (more with the car's stiff springs)
            float hV = Mathf.Clamp((h - susHPrev) / dt, -4f, 4f);
            float pV = Mathf.Clamp((pitchG - susPGPrev) / dt, -60f, 60f);
            float rV = Mathf.Clamp((rollG - susRGPrev) / dt, -60f, 60f);
            susHPrev = h; susPGPrev = pitchG; susRGPrev = rollG;

            Spring(ref susY, ref susYV, h, hV, w, z, dt);
            Spring(ref susP, ref susPV, pitchT, pV, w * 0.9f, z, dt);
            Spring(ref susR, ref susRV, rollT, rV, w * 0.9f, z, dt);
            Stop(ref susY, ref susYV, h, hV, travel);
            Stop(ref susP, ref susPV, pitchG, pV, travelAng);
            Stop(ref susR, ref susRV, rollG, rV, travelAng);

            newPos.y = susY;
            float pr = susP * Mathf.Deg2Rad, rr = susR * Mathf.Deg2Rad;
            Vector3 fb = f * Mathf.Cos(pr) + Vector3.up * Mathf.Sin(pr);
            Vector3 rb = r * Mathf.Cos(rr) + Vector3.up * Mathf.Sin(rr);
            Vector3 nb = Vector3.Cross(fb, rb);
            if (nb.y < 0f) nb = -nb;
            if (nb.sqrMagnitude > 1e-6f) rot = Quaternion.FromToRotation(rot * Vector3.up, nb.normalized) * rot;
        }

        /// <summary>One spring-damper step (stable at any frame rate the game allows: dt is at most 0.05 s).</summary>
        static void Spring(ref float x, ref float v, float target, float targetV, float w, float z, float dt)
        {
            v += (w * w * (target - x) + 2f * z * w * (targetV - v)) * dt;
            x += v * dt;
        }

        /// <summary>Bump stops: past the travel the body moves with the ground.</summary>
        static void Stop(ref float x, ref float v, float target, float targetV, float travel)
        {
            float e = x - target;
            if (e > travel) { x = target + travel; if (v > targetV) v = targetV; }
            else if (e < -travel) { x = target - travel; if (v < targetV) v = targetV; }
        }

        bool Ground(Vector3 xz, float yRef, out Vector3 point) { return Ground(xz, yRef, float.MaxValue, out point); }

        /// <summary>The ground at this place, for something that is at the height yRef. top: what is higher than this is a roof over it (unless it is the terrain, or there is nothing else).</summary>
        bool Ground(Vector3 xz, float yRef, float top, out Vector3 point)
        {
            point = Vector3.zero;
            // 1) nearby, from 2.5 m above the vehicle; 2) on a very steep slope the ground ahead (or behind) is higher than that and the
            // ray started INSIDE the hill (it hits nothing: the vehicle fell through the floor): again from 8 m higher, taking the ground
            // closest to the vehicle's height (not a roof or a tree above it); 3) nothing yet (cliff, hole): much farther down
            for (int pass = 0; pass < 3; pass++)
            {
                float y0 = yRef + (pass == 1 ? 10.5f : 2.5f);
                int n = Physics.RaycastNonAlloc(new Vector3(xz.x, y0, xz.z), Vector3.down, hitBuf, pass == 0 ? 8f : pass == 1 ? 16f : 400f, ~0, QueryTriggerInteraction.Ignore);
                float best = float.MaxValue;
                bool exists = false;
                for (int i = 0; i < n; i++)
                {
                    RaycastHit h = hitBuf[i];
                    if (h.collider == null || Own(h.collider)) continue;
                    float y = h.point.y;
                    float score = pass == 1 ? Math.Abs(y - yRef) : pass == 0 && y > top && h.collider.gameObject.layer != 8 ? 1000f + y : h.distance;
                    if (score < best) { best = score; point = h.point; exists = true; groundCol = h.collider; }
                }
                if (exists) return true;
            }
            return false;
        }
    }
}
