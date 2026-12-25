using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using ModSettings;
using UnityEngine;

namespace WorkingVehicles
{
    /// <summary>
    /// The mod's page in "Mod Options" (uses the ModSettings mod, which you already have installed), in panels that open and close (the user: one per
    /// vehicle, so nobody has to look for things one by one). A field called panel... opens one: every field after it, up to the next panel, is inside.
    /// The panels start closed and are not saved. What they need from ModSettings is in OptionsPage.cs.
    /// </summary>
    internal class Options : JsonModSettings
    {
        public static Options I;

        // ------------------------------------------------------------------ the vehicles: one panel each

        [Section("WV.sec.vehicles", Localize = true)]
        [TLD.TinyJSON.Exclude]
        [Name("WV.panelTruck.Name", Localize = true)]
        [Description("WV.panelTruck.Description", Localize = true)]
        [Choice("WV.panel.Closed", "WV.panel.Open", Localize = true)]
        public bool panelTruck = false;

        [Name("WV.cameraX.Name", Localize = true)]
        [Description("WV.cameraX.Description", Localize = true)]
        [Slider(-0.8f, 0.8f, NumberFormat = "{0:F2}")]
        public float cameraX = Built.TruckX;

        [Name("WV.cameraY.Name", Localize = true)]
        [Description("WV.cameraY.Description", Localize = true)]
        [Slider(-0.4f, 0.4f, NumberFormat = "{0:F2}")]
        public float cameraY = Built.TruckY;

        [Name("WV.cameraZ.Name", Localize = true)]
        [Description("WV.cameraZ.Description", Localize = true)]
        [Slider(-0.6f, 0.6f, NumberFormat = "{0:F2}")]
        public float cameraZ = 0f;

        [Name("WV.engineSize.Name", Localize = true)]
        [Description("WV.engineSize.Description", Localize = true)]
        [Slider(0.5f, 1.2f, NumberFormat = "{0:F2}")]
        public float engineSize = Built.TruckSize;

        [Name("WV.engineHeight.Name", Localize = true)]
        [Description("WV.engineHeight.Description", Localize = true)]
        [Slider(-0.6f, 0.4f, NumberFormat = "{0:F2}")]
        public float engineHeight = Built.TruckHeight;

        [Name("WV.engineForward.Name", Localize = true)]
        [Description("WV.engineForward.Description", Localize = true)]
        [Slider(-0.8f, 0.8f, NumberFormat = "{0:F2}")]
        public float engineForward = 0f;

        [Name("WV.dashboardSize.Name", Localize = true)]
        [Description("WV.dashboardSize.Description", Localize = true)]
        [Slider(0.5f, 2f, NumberFormat = "{0:F2}")]
        public float dashboardSize = 1f;

        [Name("WV.vehicleVolume.Name", Localize = true)]
        [Description("WV.vehicleVolume.Description", Localize = true)]
        [Slider(0f, 3f, NumberFormat = "{0:F2}")]
        public float truckVolume = 1f;

        [Name("WV.steeringSpeed.Name", Localize = true)]
        [Description("WV.steeringSpeed.Description", Localize = true)]
        [Slider(0.2f, 3f, NumberFormat = "{0:F2}")]
        public float steeringSpeed = 1f;

        [Name("WV.steeringAdjust.Name", Localize = true)]
        [Description("WV.steeringAdjust.Description", Localize = true)]
        [Slider(-180f, 180f)]
        public float steeringAdjust = 0f;

        [Name("WV.kmPerLiter.Name", Localize = true)]
        [Description("WV.kmPerLiter.Description", Localize = true)]
        [Slider(3f, 30f)]
        public float kmPerLiter = Built.KmPerLiter;

        [TLD.TinyJSON.Exclude]
        [Name("WV.panelCar.Name", Localize = true)]
        [Description("WV.panelCar.Description", Localize = true)]
        [Choice("WV.panel.Closed", "WV.panel.Open", Localize = true)]
        public bool panelCar = false;

        [Name("WV.cameraX.Name", Localize = true)]
        [Description("WV.cameraX.Description", Localize = true)]
        [Slider(-0.8f, 0.8f, NumberFormat = "{0:F2}")]
        public float carCameraX = Built.CarX;

        [Name("WV.cameraY.Name", Localize = true)]
        [Description("WV.cameraY.Description", Localize = true)]
        [Slider(-0.4f, 0.4f, NumberFormat = "{0:F2}")]
        public float carCameraY = Built.CarY;

        [Name("WV.cameraZ.Name", Localize = true)]
        [Description("WV.cameraZ.Description", Localize = true)]
        [Slider(-0.6f, 0.6f, NumberFormat = "{0:F2}")]
        public float carCameraZ = 0f;

        [Name("WV.engineSize.Name", Localize = true)]
        [Description("WV.engineSize.Description", Localize = true)]
        [Slider(0.5f, 1.2f, NumberFormat = "{0:F2}")]
        public float carEngineSize = Built.CarSize;

        [Name("WV.engineHeight.Name", Localize = true)]
        [Description("WV.engineHeight.Description", Localize = true)]
        [Slider(-0.6f, 0.4f, NumberFormat = "{0:F2}")]
        public float carEngineHeight = Built.CarHeight;

        [Name("WV.engineForward.Name", Localize = true)]
        [Description("WV.engineForward.Description", Localize = true)]
        [Slider(-0.8f, 0.8f, NumberFormat = "{0:F2}")]
        public float carEngineForward = 0f;

        [Name("WV.dashboardSize.Name", Localize = true)]
        [Description("WV.dashboardSize.Description", Localize = true)]
        [Slider(0.5f, 2f, NumberFormat = "{0:F2}")]
        public float carDashboardSize = 1f;

        [Name("WV.vehicleVolume.Name", Localize = true)]
        [Description("WV.vehicleVolume.Description", Localize = true)]
        [Slider(0f, 3f, NumberFormat = "{0:F2}")]
        public float carVolume = 1f;

        [Name("WV.steeringSpeed.Name", Localize = true)]
        [Description("WV.steeringSpeed.Description", Localize = true)]
        [Slider(0.2f, 3f, NumberFormat = "{0:F2}")]
        public float carSteeringSpeed = 1f;

        [Name("WV.steeringAdjust.Name", Localize = true)]
        [Description("WV.steeringAdjust.Description", Localize = true)]
        [Slider(-180f, 180f)]
        public float carSteeringAdjust = 0f;

        [Name("WV.kmPerLiter.Name", Localize = true)]
        [Description("WV.kmPerLiter.Description", Localize = true)]
        [Slider(3f, 30f)]
        public float carKmPerLiter = Built.KmPerLiter;

        [TLD.TinyJSON.Exclude]
        [Name("WV.panelBus.Name", Localize = true)]
        [Description("WV.panelBus.Description", Localize = true)]
        [Choice("WV.panel.Closed", "WV.panel.Open", Localize = true)]
        public bool panelBus = false;

        [Name("WV.cameraX.Name", Localize = true)]
        [Description("WV.cameraX.Description", Localize = true)]
        [Slider(-0.8f, 0.8f, NumberFormat = "{0:F2}")]
        public float busCameraX = 0f;

        [Name("WV.cameraY.Name", Localize = true)]
        [Description("WV.cameraY.Description", Localize = true)]
        [Slider(-0.4f, 0.4f, NumberFormat = "{0:F2}")]
        public float busCameraY = 0f;

        [Name("WV.cameraZ.Name", Localize = true)]
        [Description("WV.cameraZ.Description", Localize = true)]
        [Slider(-0.6f, 0.6f, NumberFormat = "{0:F2}")]
        public float busCameraZ = 0f;

        [Name("WV.engineSize.Name", Localize = true)]
        [Description("WV.engineSize.Description", Localize = true)]
        [Slider(0.5f, 2f, NumberFormat = "{0:F2}")]
        public float busEngineSize = Built.BusSize;

        [Name("WV.engineHeight.Name", Localize = true)]
        [Description("WV.engineHeight.Description", Localize = true)]
        [Slider(-0.8f, 0.6f, NumberFormat = "{0:F2}")]
        public float busEngineHeight = Built.BusHeight;

        [Name("WV.engineForward.Name", Localize = true)]
        [Description("WV.engineForward.Description", Localize = true)]
        [Slider(-0.8f, 0.8f, NumberFormat = "{0:F2}")]
        public float busEngineForward = 0f;

        [Name("WV.dashboardSize.Name", Localize = true)]
        [Description("WV.dashboardSize.Description", Localize = true)]
        [Slider(0.5f, 2f, NumberFormat = "{0:F2}")]
        public float busDashboardSize = Built.BusDashboard;

        [Name("WV.vehicleVolume.Name", Localize = true)]
        [Description("WV.vehicleVolume.Description", Localize = true)]
        [Slider(0f, 3f, NumberFormat = "{0:F2}")]
        public float busVolume = 1f;

        [Name("WV.turboVolume.Name", Localize = true)]
        [Description("WV.turboVolume.Description", Localize = true)]
        [Slider(0f, 3f, NumberFormat = "{0:F2}")]
        public float turboVolume = 0.9732895f;

        [Name("WV.steeringSpeed.Name", Localize = true)]
        [Description("WV.steeringSpeed.Description", Localize = true)]
        [Slider(0.2f, 3f, NumberFormat = "{0:F2}")]
        public float busSteeringSpeed = 1f;

        [Name("WV.steeringAdjust.Name", Localize = true)]
        [Description("WV.steeringAdjust.Description", Localize = true)]
        [Slider(-180f, 180f)]
        public float busSteeringAdjust = 0f;

        [Name("WV.kmPerLiter.Name", Localize = true)]
        [Description("WV.kmPerLiter.Description", Localize = true)]
        [Slider(3f, 30f)]
        public float busKmPerLiter = Built.KmPerLiter;

        [TLD.TinyJSON.Exclude]
        [Name("WV.cadwell.Name", Localize = true)]
        [Description("WV.panelOwn.Description", Localize = true)]
        [Choice("WV.panel.Closed", "WV.panel.Open", Localize = true)]
        public bool panelCadwell = false;

        [Name("WV.inGame.Name", Localize = true)]
        [Description("WV.cadwell.Description", Localize = true)]
        public bool cadwell = true;

        [Name("WV.topSpeed.Name", Localize = true)]
        [Description("WV.topSpeed.Description", Localize = true)]
        [Slider(30f, 200f, 171, NumberFormat = "{0:F0}")]
        public float cadwellTopSpeed = Built.CadwellTop;

        [Name("WV.trunkKg.Name", Localize = true)]
        [Description("WV.trunkKg.Description", Localize = true)]
        [Slider(5f, 500f, 100, NumberFormat = "{0:F0}")]
        public float cadwellTrunkKg = Built.TrunkKg;

        [Name("WV.cameraX.Name", Localize = true)]
        [Description("WV.cameraX.Description", Localize = true)]
        [Slider(-0.8f, 0.8f, NumberFormat = "{0:F2}")]
        public float cadwellCameraX = 0f;

        [Name("WV.cameraY.Name", Localize = true)]
        [Description("WV.cameraY.Description", Localize = true)]
        [Slider(-0.4f, 0.4f, NumberFormat = "{0:F2}")]
        public float cadwellCameraY = 0f;

        [Name("WV.cameraZ.Name", Localize = true)]
        [Description("WV.cameraZ.Description", Localize = true)]
        [Slider(-0.6f, 0.6f, NumberFormat = "{0:F2}")]
        public float cadwellCameraZ = 0f;

        [Name("WV.engineSize.Name", Localize = true)]
        [Description("WV.engineSize.Description", Localize = true)]
        [Slider(0.5f, 1.2f, NumberFormat = "{0:F2}")]
        public float cadwellEngineSize = Built.CadwellSize;

        [Name("WV.engineHeight.Name", Localize = true)]
        [Description("WV.engineHeight.Description", Localize = true)]
        [Slider(-0.3f, 0.3f, NumberFormat = "{0:F2}")]
        public float cadwellEngineHeight = 0f;

        [Name("WV.engineForward.Name", Localize = true)]
        [Description("WV.engineForward.Description", Localize = true)]
        [Slider(-0.6f, 0.6f, NumberFormat = "{0:F2}")]
        public float cadwellEngineForward = 0f;

        [Name("WV.vehicleVolume.Name", Localize = true)]
        [Description("WV.vehicleVolume.Description", Localize = true)]
        [Slider(0f, 3f, NumberFormat = "{0:F2}")]
        public float cadwellVolume = 1f;

        [Name("WV.steeringSpeed.Name", Localize = true)]
        [Description("WV.steeringSpeed.Description", Localize = true)]
        [Slider(0.2f, 3f, NumberFormat = "{0:F2}")]
        public float cadwellSteeringSpeed = 1f;

        [Name("WV.kmPerLiter.Name", Localize = true)]
        [Description("WV.kmPerLiter.Description", Localize = true)]
        [Slider(3f, 30f)]
        public float cadwellKmPerLiter = Built.KmPerLiter;

        [TLD.TinyJSON.Exclude]
        [Name("WV.oldfield.Name", Localize = true)]
        [Description("WV.panelOwn.Description", Localize = true)]
        [Choice("WV.panel.Closed", "WV.panel.Open", Localize = true)]
        public bool panelOldfield = false;

        [Name("WV.inGame.Name", Localize = true)]
        [Description("WV.oldfield.Description", Localize = true)]
        public bool oldfield = true;

        [Name("WV.topSpeed.Name", Localize = true)]
        [Description("WV.topSpeed.Description", Localize = true)]
        [Slider(30f, 200f, 171, NumberFormat = "{0:F0}")]
        public float oldfieldTopSpeed = Built.OldfieldTop;

        [Name("WV.trunkKg.Name", Localize = true)]
        [Description("WV.trunkKg.Description", Localize = true)]
        [Slider(5f, 500f, 100, NumberFormat = "{0:F0}")]
        public float oldfieldTrunkKg = Built.TrunkKg;

        [Name("WV.cameraX.Name", Localize = true)]
        [Description("WV.cameraX.Description", Localize = true)]
        [Slider(-0.8f, 0.8f, NumberFormat = "{0:F2}")]
        public float oldfieldCameraX = 0f;

        [Name("WV.cameraY.Name", Localize = true)]
        [Description("WV.cameraY.Description", Localize = true)]
        [Slider(-0.4f, 0.4f, NumberFormat = "{0:F2}")]
        public float oldfieldCameraY = 0f;

        [Name("WV.cameraZ.Name", Localize = true)]
        [Description("WV.cameraZ.Description", Localize = true)]
        [Slider(-0.6f, 0.6f, NumberFormat = "{0:F2}")]
        public float oldfieldCameraZ = 0f;

        [Name("WV.engineSize.Name", Localize = true)]
        [Description("WV.engineSize.Description", Localize = true)]
        [Slider(0.5f, 1.2f, NumberFormat = "{0:F2}")]
        public float oldfieldEngineSize = Built.OldfieldSize;

        [Name("WV.engineHeight.Name", Localize = true)]
        [Description("WV.engineHeight.Description", Localize = true)]
        [Slider(-0.3f, 0.3f, NumberFormat = "{0:F2}")]
        public float oldfieldEngineHeight = 0f;

        [Name("WV.engineForward.Name", Localize = true)]
        [Description("WV.engineForward.Description", Localize = true)]
        [Slider(-0.6f, 0.6f, NumberFormat = "{0:F2}")]
        public float oldfieldEngineForward = 0f;

        [Name("WV.vehicleVolume.Name", Localize = true)]
        [Description("WV.vehicleVolume.Description", Localize = true)]
        [Slider(0f, 3f, NumberFormat = "{0:F2}")]
        public float oldfieldVolume = 1f;

        [Name("WV.steeringSpeed.Name", Localize = true)]
        [Description("WV.steeringSpeed.Description", Localize = true)]
        [Slider(0.2f, 3f, NumberFormat = "{0:F2}")]
        public float oldfieldSteeringSpeed = 1f;

        [Name("WV.kmPerLiter.Name", Localize = true)]
        [Description("WV.kmPerLiter.Description", Localize = true)]
        [Slider(3f, 30f)]
        public float oldfieldKmPerLiter = Built.KmPerLiter;

        [TLD.TinyJSON.Exclude]
        [Name("WV.foster.Name", Localize = true)]
        [Description("WV.panelOwn.Description", Localize = true)]
        [Choice("WV.panel.Closed", "WV.panel.Open", Localize = true)]
        public bool panelFoster = false;

        [Name("WV.inGame.Name", Localize = true)]
        [Description("WV.foster.Description", Localize = true)]
        public bool foster = true;

        [Name("WV.topSpeed.Name", Localize = true)]
        [Description("WV.topSpeed.Description", Localize = true)]
        [Slider(30f, 200f, 171, NumberFormat = "{0:F0}")]
        public float fosterTopSpeed = Built.FosterTop;

        [Name("WV.trunkKg.Name", Localize = true)]
        [Description("WV.trunkKg.Description", Localize = true)]
        [Slider(5f, 500f, 100, NumberFormat = "{0:F0}")]
        public float fosterTrunkKg = Built.TrunkKg;

        [Name("WV.cameraX.Name", Localize = true)]
        [Description("WV.cameraX.Description", Localize = true)]
        [Slider(-0.8f, 0.8f, NumberFormat = "{0:F2}")]
        public float fosterCameraX = 0f;

        [Name("WV.cameraY.Name", Localize = true)]
        [Description("WV.cameraY.Description", Localize = true)]
        [Slider(-0.4f, 0.4f, NumberFormat = "{0:F2}")]
        public float fosterCameraY = 0f;

        [Name("WV.cameraZ.Name", Localize = true)]
        [Description("WV.cameraZ.Description", Localize = true)]
        [Slider(-0.6f, 0.6f, NumberFormat = "{0:F2}")]
        public float fosterCameraZ = 0f;

        [Name("WV.engineSize.Name", Localize = true)]
        [Description("WV.engineSize.Description", Localize = true)]
        [Slider(0.5f, 1.2f, NumberFormat = "{0:F2}")]
        public float fosterEngineSize = Built.FosterSize;

        [Name("WV.engineHeight.Name", Localize = true)]
        [Description("WV.engineHeight.Description", Localize = true)]
        [Slider(-0.3f, 0.3f, NumberFormat = "{0:F2}")]
        public float fosterEngineHeight = 0f;

        [Name("WV.engineForward.Name", Localize = true)]
        [Description("WV.engineForward.Description", Localize = true)]
        [Slider(-0.6f, 0.6f, NumberFormat = "{0:F2}")]
        public float fosterEngineForward = 0f;

        [Name("WV.vehicleVolume.Name", Localize = true)]
        [Description("WV.vehicleVolume.Description", Localize = true)]
        [Slider(0f, 3f, NumberFormat = "{0:F2}")]
        public float fosterVolume = 1f;

        [Name("WV.steeringSpeed.Name", Localize = true)]
        [Description("WV.steeringSpeed.Description", Localize = true)]
        [Slider(0.2f, 3f, NumberFormat = "{0:F2}")]
        public float fosterSteeringSpeed = 1f;

        [Name("WV.kmPerLiter.Name", Localize = true)]
        [Description("WV.kmPerLiter.Description", Localize = true)]
        [Slider(3f, 30f)]
        public float fosterKmPerLiter = Built.KmPerLiter;

        [TLD.TinyJSON.Exclude]
        [Name("WV.sunday.Name", Localize = true)]
        [Description("WV.panelOwn.Description", Localize = true)]
        [Choice("WV.panel.Closed", "WV.panel.Open", Localize = true)]
        public bool panelSunday = false;

        [Name("WV.inGame.Name", Localize = true)]
        [Description("WV.sunday.Description", Localize = true)]
        public bool sunday = true;

        [Name("WV.topSpeed.Name", Localize = true)]
        [Description("WV.topSpeed.Description", Localize = true)]
        [Slider(30f, 200f, 171, NumberFormat = "{0:F0}")]
        public float sundayTopSpeed = Built.SnowmobileTop;

        [Name("WV.trunkKg.Name", Localize = true)]
        [Description("WV.trunkKg.Description", Localize = true)]
        [Slider(5f, 500f, 100, NumberFormat = "{0:F0}")]
        public float sundayTrunkKg = Built.SnowmobileKg;

        [Name("WV.cameraX.Name", Localize = true)]
        [Description("WV.cameraX.Description", Localize = true)]
        [Slider(-0.8f, 0.8f, NumberFormat = "{0:F2}")]
        public float sundayCameraX = 0f;

        [Name("WV.cameraY.Name", Localize = true)]
        [Description("WV.cameraY.Description", Localize = true)]
        [Slider(-0.4f, 0.4f, NumberFormat = "{0:F2}")]
        public float sundayCameraY = 0f;

        [Name("WV.cameraZ.Name", Localize = true)]
        [Description("WV.cameraZ.Description", Localize = true)]
        [Slider(-0.6f, 0.6f, NumberFormat = "{0:F2}")]
        public float sundayCameraZ = 0f;

        [Name("WV.engineSize.Name", Localize = true)]
        [Description("WV.engineSize.Description", Localize = true)]
        [Slider(0.7f, 1.4f, NumberFormat = "{0:F2}")]
        public float sundayEngineSize = Built.SundaySize;

        [Name("WV.engineHeight.Name", Localize = true)]
        [Description("WV.engineHeight.Description", Localize = true)]
        [Slider(-0.3f, 0.3f, NumberFormat = "{0:F2}")]
        public float sundayEngineHeight = 0f;

        [Name("WV.engineForward.Name", Localize = true)]
        [Description("WV.engineForward.Description", Localize = true)]
        [Slider(-0.3f, 0.3f, NumberFormat = "{0:F2}")]
        public float sundayEngineForward = 0f;

        [Name("WV.vehicleVolume.Name", Localize = true)]
        [Description("WV.vehicleVolume.Description", Localize = true)]
        [Slider(0f, 3f, NumberFormat = "{0:F2}")]
        public float sundayVolume = 1f;

        [Name("WV.steeringSpeed.Name", Localize = true)]
        [Description("WV.steeringSpeed.Description", Localize = true)]
        [Slider(0.2f, 3f, NumberFormat = "{0:F2}")]
        public float sundaySteeringSpeed = 1f;

        [Name("WV.kmPerLiter.Name", Localize = true)]
        [Description("WV.kmPerLiter.Description", Localize = true)]
        [Slider(3f, 30f)]
        public float sundayKmPerLiter = Built.KmPerLiter;

        [TLD.TinyJSON.Exclude]
        [Name("WV.fosterG1.Name", Localize = true)]
        [Description("WV.panelOwn.Description", Localize = true)]
        [Choice("WV.panel.Closed", "WV.panel.Open", Localize = true)]
        public bool panelFosterG1 = false;

        [Name("WV.inGame.Name", Localize = true)]
        [Description("WV.fosterG1.Description", Localize = true)]
        public bool fosterG1 = true;

        [Name("WV.topSpeed.Name", Localize = true)]
        [Description("WV.topSpeed.Description", Localize = true)]
        [Slider(30f, 200f, 171, NumberFormat = "{0:F0}")]
        public float fosterG1TopSpeed = Built.FosterG1Top;

        [Name("WV.trunkKg.Name", Localize = true)]
        [Description("WV.trunkKg.Description", Localize = true)]
        [Slider(5f, 500f, 100, NumberFormat = "{0:F0}")]
        public float fosterG1TrunkKg = Built.TrunkKg;

        [Name("WV.cameraX.Name", Localize = true)]
        [Description("WV.cameraX.Description", Localize = true)]
        [Slider(-0.8f, 0.8f, NumberFormat = "{0:F2}")]
        public float fosterG1CameraX = 0f;

        [Name("WV.cameraY.Name", Localize = true)]
        [Description("WV.cameraY.Description", Localize = true)]
        [Slider(-0.4f, 0.4f, NumberFormat = "{0:F2}")]
        public float fosterG1CameraY = 0f;

        [Name("WV.cameraZ.Name", Localize = true)]
        [Description("WV.cameraZ.Description", Localize = true)]
        [Slider(-0.6f, 0.6f, NumberFormat = "{0:F2}")]
        public float fosterG1CameraZ = 0f;

        [Name("WV.engineSize.Name", Localize = true)]
        [Description("WV.engineSize.Description", Localize = true)]
        [Slider(0.8f, 1.4f, NumberFormat = "{0:F2}")]
        public float fosterG1EngineSize = Built.FosterG1Size;

        [Name("WV.engineHeight.Name", Localize = true)]
        [Description("WV.engineHeight.Description", Localize = true)]
        [Slider(-0.3f, 0.3f, NumberFormat = "{0:F2}")]
        public float fosterG1EngineHeight = 0f;

        [Name("WV.engineForward.Name", Localize = true)]
        [Description("WV.engineForward.Description", Localize = true)]
        [Slider(-0.3f, 0.3f, NumberFormat = "{0:F2}")]
        public float fosterG1EngineForward = 0f;

        [Name("WV.vehicleVolume.Name", Localize = true)]
        [Description("WV.vehicleVolume.Description", Localize = true)]
        [Slider(0f, 3f, NumberFormat = "{0:F2}")]
        public float fosterG1Volume = 1f;

        [Name("WV.steeringSpeed.Name", Localize = true)]
        [Description("WV.steeringSpeed.Description", Localize = true)]
        [Slider(0.2f, 3f, NumberFormat = "{0:F2}")]
        public float fosterG1SteeringSpeed = 1f;

        [Name("WV.kmPerLiter.Name", Localize = true)]
        [Description("WV.kmPerLiter.Description", Localize = true)]
        [Slider(3f, 30f)]
        public float fosterG1KmPerLiter = Built.KmPerLiter;

        [TLD.TinyJSON.Exclude]
        [Name("WV.menzer.Name", Localize = true)]
        [Description("WV.panelOwn.Description", Localize = true)]
        [Choice("WV.panel.Closed", "WV.panel.Open", Localize = true)]
        public bool panelMenzer = false;

        [Name("WV.inGame.Name", Localize = true)]
        [Description("WV.menzer.Description", Localize = true)]
        public bool menzer = true;

        [Name("WV.topSpeed.Name", Localize = true)]
        [Description("WV.topSpeed.Description", Localize = true)]
        [Slider(30f, 200f, 171, NumberFormat = "{0:F0}")]
        public float menzerTopSpeed = Built.MenzerTop;

        [Name("WV.trunkKg.Name", Localize = true)]
        [Description("WV.trunkKg.Description", Localize = true)]
        [Slider(5f, 500f, 100, NumberFormat = "{0:F0}")]
        public float menzerTrunkKg = Built.TrunkKg;

        [Name("WV.cameraX.Name", Localize = true)]
        [Description("WV.cameraX.Description", Localize = true)]
        [Slider(-0.8f, 0.8f, NumberFormat = "{0:F2}")]
        public float menzerCameraX = 0f;

        [Name("WV.cameraY.Name", Localize = true)]
        [Description("WV.cameraY.Description", Localize = true)]
        [Slider(-0.4f, 0.4f, NumberFormat = "{0:F2}")]
        public float menzerCameraY = 0f;

        [Name("WV.cameraZ.Name", Localize = true)]
        [Description("WV.cameraZ.Description", Localize = true)]
        [Slider(-0.6f, 0.6f, NumberFormat = "{0:F2}")]
        public float menzerCameraZ = 0f;

        [Name("WV.engineSize.Name", Localize = true)]
        [Description("WV.engineSize.Description", Localize = true)]
        [Slider(0.8f, 1.4f, NumberFormat = "{0:F2}")]
        public float menzerEngineSize = Built.MenzerSize;

        [Name("WV.engineHeight.Name", Localize = true)]
        [Description("WV.engineHeight.Description", Localize = true)]
        [Slider(-0.3f, 0.3f, NumberFormat = "{0:F2}")]
        public float menzerEngineHeight = 0f;

        [Name("WV.engineForward.Name", Localize = true)]
        [Description("WV.engineForward.Description", Localize = true)]
        [Slider(-0.3f, 0.3f, NumberFormat = "{0:F2}")]
        public float menzerEngineForward = 0f;

        [Name("WV.vehicleVolume.Name", Localize = true)]
        [Description("WV.vehicleVolume.Description", Localize = true)]
        [Slider(0f, 3f, NumberFormat = "{0:F2}")]
        public float menzerVolume = 1f;

        [Name("WV.steeringSpeed.Name", Localize = true)]
        [Description("WV.steeringSpeed.Description", Localize = true)]
        [Slider(0.2f, 3f, NumberFormat = "{0:F2}")]
        public float menzerSteeringSpeed = 1f;

        [Name("WV.kmPerLiter.Name", Localize = true)]
        [Description("WV.kmPerLiter.Description", Localize = true)]
        [Slider(3f, 30f)]
        public float menzerKmPerLiter = Built.KmPerLiter;

        [TLD.TinyJSON.Exclude]
        [Name("WV.brazer.Name", Localize = true)]
        [Description("WV.panelOwn.Description", Localize = true)]
        [Choice("WV.panel.Closed", "WV.panel.Open", Localize = true)]
        public bool panelBrazer = false;

        [Name("WV.inGame.Name", Localize = true)]
        [Description("WV.brazer.Description", Localize = true)]
        public bool brazer = true;

        [Name("WV.topSpeed.Name", Localize = true)]
        [Description("WV.topSpeed.Description", Localize = true)]
        [Slider(30f, 200f, 171, NumberFormat = "{0:F0}")]
        public float brazerTopSpeed = Built.BrazerTop;

        [Name("WV.trunkKg.Name", Localize = true)]
        [Description("WV.trunkKg.Description", Localize = true)]
        [Slider(5f, 500f, 100, NumberFormat = "{0:F0}")]
        public float brazerTrunkKg = Built.TrunkKg;

        [Name("WV.cameraX.Name", Localize = true)]
        [Description("WV.cameraX.Description", Localize = true)]
        [Slider(-0.8f, 0.8f, NumberFormat = "{0:F2}")]
        public float brazerCameraX = 0f;

        [Name("WV.cameraY.Name", Localize = true)]
        [Description("WV.cameraY.Description", Localize = true)]
        [Slider(-0.4f, 0.4f, NumberFormat = "{0:F2}")]
        public float brazerCameraY = 0f;

        [Name("WV.cameraZ.Name", Localize = true)]
        [Description("WV.cameraZ.Description", Localize = true)]
        [Slider(-0.6f, 0.6f, NumberFormat = "{0:F2}")]
        public float brazerCameraZ = 0f;

        [Name("WV.engineSize.Name", Localize = true)]
        [Description("WV.engineSize.Description", Localize = true)]
        [Slider(0.8f, 1.4f, NumberFormat = "{0:F2}")]
        public float brazerEngineSize = Built.BrazerSize;

        [Name("WV.engineHeight.Name", Localize = true)]
        [Description("WV.engineHeight.Description", Localize = true)]
        [Slider(-0.3f, 0.3f, NumberFormat = "{0:F2}")]
        public float brazerEngineHeight = 0f;

        [Name("WV.engineForward.Name", Localize = true)]
        [Description("WV.engineForward.Description", Localize = true)]
        [Slider(-0.3f, 0.3f, NumberFormat = "{0:F2}")]
        public float brazerEngineForward = 0f;

        [Name("WV.vehicleVolume.Name", Localize = true)]
        [Description("WV.vehicleVolume.Description", Localize = true)]
        [Slider(0f, 3f, NumberFormat = "{0:F2}")]
        public float brazerVolume = 1f;

        [Name("WV.steeringSpeed.Name", Localize = true)]
        [Description("WV.steeringSpeed.Description", Localize = true)]
        [Slider(0.2f, 3f, NumberFormat = "{0:F2}")]
        public float brazerSteeringSpeed = 1f;

        [Name("WV.kmPerLiter.Name", Localize = true)]
        [Description("WV.kmPerLiter.Description", Localize = true)]
        [Slider(3f, 30f)]
        public float brazerKmPerLiter = Built.KmPerLiter;

        [TLD.TinyJSON.Exclude]
        [Name("WV.gustav.Name", Localize = true)]
        [Description("WV.panelOwn.Description", Localize = true)]
        [Choice("WV.panel.Closed", "WV.panel.Open", Localize = true)]
        public bool panelGustav = false;

        [Name("WV.inGame.Name", Localize = true)]
        [Description("WV.gustav.Description", Localize = true)]
        public bool gustav = true;

        [Name("WV.topSpeed.Name", Localize = true)]
        [Description("WV.topSpeed.Description", Localize = true)]
        [Slider(30f, 200f, 171, NumberFormat = "{0:F0}")]
        public float gustavTopSpeed = Built.GustavTop;

        [Name("WV.trunkKg.Name", Localize = true)]
        [Description("WV.trunkKg.Description", Localize = true)]
        [Slider(5f, 500f, 100, NumberFormat = "{0:F0}")]
        public float gustavTrunkKg = Built.TrunkKg;

        [Name("WV.cameraX.Name", Localize = true)]
        [Description("WV.cameraX.Description", Localize = true)]
        [Slider(-0.8f, 0.8f, NumberFormat = "{0:F2}")]
        public float gustavCameraX = 0f;

        [Name("WV.cameraY.Name", Localize = true)]
        [Description("WV.cameraY.Description", Localize = true)]
        [Slider(-0.4f, 0.4f, NumberFormat = "{0:F2}")]
        public float gustavCameraY = 0f;

        [Name("WV.cameraZ.Name", Localize = true)]
        [Description("WV.cameraZ.Description", Localize = true)]
        [Slider(-0.6f, 0.6f, NumberFormat = "{0:F2}")]
        public float gustavCameraZ = 0f;

        [Name("WV.engineSize.Name", Localize = true)]
        [Description("WV.engineSize.Description", Localize = true)]
        [Slider(0.8f, 1.4f, NumberFormat = "{0:F2}")]
        public float gustavEngineSize = Built.GustavSize;

        [Name("WV.engineHeight.Name", Localize = true)]
        [Description("WV.engineHeight.Description", Localize = true)]
        [Slider(-0.3f, 0.3f, NumberFormat = "{0:F2}")]
        public float gustavEngineHeight = 0f;

        [Name("WV.engineForward.Name", Localize = true)]
        [Description("WV.engineForward.Description", Localize = true)]
        [Slider(-0.3f, 0.3f, NumberFormat = "{0:F2}")]
        public float gustavEngineForward = 0f;

        [Name("WV.vehicleVolume.Name", Localize = true)]
        [Description("WV.vehicleVolume.Description", Localize = true)]
        [Slider(0f, 3f, NumberFormat = "{0:F2}")]
        public float gustavVolume = 1f;

        [Name("WV.steeringSpeed.Name", Localize = true)]
        [Description("WV.steeringSpeed.Description", Localize = true)]
        [Slider(0.2f, 3f, NumberFormat = "{0:F2}")]
        public float gustavSteeringSpeed = 1f;

        [Name("WV.kmPerLiter.Name", Localize = true)]
        [Description("WV.kmPerLiter.Description", Localize = true)]
        [Slider(3f, 30f)]
        public float gustavKmPerLiter = Built.KmPerLiter;

        [TLD.TinyJSON.Exclude]
        [Name("WV.arrow.Name", Localize = true)]
        [Description("WV.panelOwn.Description", Localize = true)]
        [Choice("WV.panel.Closed", "WV.panel.Open", Localize = true)]
        public bool panelArrow = false;

        [Name("WV.inGame.Name", Localize = true)]
        [Description("WV.arrow.Description", Localize = true)]
        public bool arrow = true;

        [Name("WV.topSpeed.Name", Localize = true)]
        [Description("WV.topSpeed.Description", Localize = true)]
        [Slider(30f, 200f, 171, NumberFormat = "{0:F0}")]
        public float arrowTopSpeed = Built.ArrowTop;

        [Name("WV.trunkKg.Name", Localize = true)]
        [Description("WV.trunkKg.Description", Localize = true)]
        [Slider(5f, 500f, 100, NumberFormat = "{0:F0}")]
        public float arrowTrunkKg = Built.TrunkKg;

        [Name("WV.cameraX.Name", Localize = true)]
        [Description("WV.cameraX.Description", Localize = true)]
        [Slider(-0.8f, 0.8f, NumberFormat = "{0:F2}")]
        public float arrowCameraX = 0f;

        [Name("WV.cameraY.Name", Localize = true)]
        [Description("WV.cameraY.Description", Localize = true)]
        [Slider(-0.4f, 0.4f, NumberFormat = "{0:F2}")]
        public float arrowCameraY = 0f;

        [Name("WV.cameraZ.Name", Localize = true)]
        [Description("WV.cameraZ.Description", Localize = true)]
        [Slider(-0.6f, 0.6f, NumberFormat = "{0:F2}")]
        public float arrowCameraZ = 0f;

        [Name("WV.engineSize.Name", Localize = true)]
        [Description("WV.engineSize.Description", Localize = true)]
        [Slider(0.8f, 1.4f, NumberFormat = "{0:F2}")]
        public float arrowEngineSize = Built.ArrowSize;

        [Name("WV.engineHeight.Name", Localize = true)]
        [Description("WV.engineHeight.Description", Localize = true)]
        [Slider(-0.3f, 0.3f, NumberFormat = "{0:F2}")]
        public float arrowEngineHeight = 0f;

        [Name("WV.engineForward.Name", Localize = true)]
        [Description("WV.engineForward.Description", Localize = true)]
        [Slider(-0.3f, 0.3f, NumberFormat = "{0:F2}")]
        public float arrowEngineForward = 0f;

        [Name("WV.vehicleVolume.Name", Localize = true)]
        [Description("WV.vehicleVolume.Description", Localize = true)]
        [Slider(0f, 3f, NumberFormat = "{0:F2}")]
        public float arrowVolume = 1f;

        [Name("WV.steeringSpeed.Name", Localize = true)]
        [Description("WV.steeringSpeed.Description", Localize = true)]
        [Slider(0.2f, 3f, NumberFormat = "{0:F2}")]
        public float arrowSteeringSpeed = 1f;

        [Name("WV.kmPerLiter.Name", Localize = true)]
        [Description("WV.kmPerLiter.Description", Localize = true)]
        [Slider(3f, 30f)]
        public float arrowKmPerLiter = Built.KmPerLiter;

        [TLD.TinyJSON.Exclude]
        [Name("WV.suburbia.Name", Localize = true)]
        [Description("WV.panelOwn.Description", Localize = true)]
        [Choice("WV.panel.Closed", "WV.panel.Open", Localize = true)]
        public bool panelSuburbia = false;

        [Name("WV.inGame.Name", Localize = true)]
        [Description("WV.suburbia.Description", Localize = true)]
        public bool suburbia = true;

        [Name("WV.topSpeed.Name", Localize = true)]
        [Description("WV.topSpeed.Description", Localize = true)]
        [Slider(30f, 200f, 171, NumberFormat = "{0:F0}")]
        public float suburbiaTopSpeed = Built.SuburbiaTop;

        [Name("WV.trunkKg.Name", Localize = true)]
        [Description("WV.trunkKg.Description", Localize = true)]
        [Slider(5f, 500f, 100, NumberFormat = "{0:F0}")]
        public float suburbiaTrunkKg = Built.TrunkKg;

        [Name("WV.cameraX.Name", Localize = true)]
        [Description("WV.cameraX.Description", Localize = true)]
        [Slider(-0.8f, 0.8f, NumberFormat = "{0:F2}")]
        public float suburbiaCameraX = 0f;

        [Name("WV.cameraY.Name", Localize = true)]
        [Description("WV.cameraY.Description", Localize = true)]
        [Slider(-0.4f, 0.4f, NumberFormat = "{0:F2}")]
        public float suburbiaCameraY = 0f;

        [Name("WV.cameraZ.Name", Localize = true)]
        [Description("WV.cameraZ.Description", Localize = true)]
        [Slider(-0.6f, 0.6f, NumberFormat = "{0:F2}")]
        public float suburbiaCameraZ = 0f;

        [Name("WV.engineSize.Name", Localize = true)]
        [Description("WV.engineSize.Description", Localize = true)]
        [Slider(0.8f, 1.4f, NumberFormat = "{0:F2}")]
        public float suburbiaEngineSize = Built.SuburbiaSize;

        [Name("WV.engineHeight.Name", Localize = true)]
        [Description("WV.engineHeight.Description", Localize = true)]
        [Slider(-0.3f, 0.3f, NumberFormat = "{0:F2}")]
        public float suburbiaEngineHeight = 0f;

        [Name("WV.engineForward.Name", Localize = true)]
        [Description("WV.engineForward.Description", Localize = true)]
        [Slider(-0.3f, 0.3f, NumberFormat = "{0:F2}")]
        public float suburbiaEngineForward = 0f;

        [Name("WV.vehicleVolume.Name", Localize = true)]
        [Description("WV.vehicleVolume.Description", Localize = true)]
        [Slider(0f, 3f, NumberFormat = "{0:F2}")]
        public float suburbiaVolume = 1f;

        [Name("WV.steeringSpeed.Name", Localize = true)]
        [Description("WV.steeringSpeed.Description", Localize = true)]
        [Slider(0.2f, 3f, NumberFormat = "{0:F2}")]
        public float suburbiaSteeringSpeed = 1f;

        [Name("WV.kmPerLiter.Name", Localize = true)]
        [Description("WV.kmPerLiter.Description", Localize = true)]
        [Slider(3f, 30f)]
        public float suburbiaKmPerLiter = Built.KmPerLiter;

        [TLD.TinyJSON.Exclude]
        [Name("WV.stallion.Name", Localize = true)]
        [Description("WV.panelOwn.Description", Localize = true)]
        [Choice("WV.panel.Closed", "WV.panel.Open", Localize = true)]
        public bool panelStallion = false;

        [Name("WV.inGame.Name", Localize = true)]
        [Description("WV.stallion.Description", Localize = true)]
        public bool stallion = true;

        [Name("WV.topSpeed.Name", Localize = true)]
        [Description("WV.topSpeed.Description", Localize = true)]
        [Slider(30f, 200f, 171, NumberFormat = "{0:F0}")]
        public float stallionTopSpeed = Built.StallionTop;

        [Name("WV.trunkKg.Name", Localize = true)]
        [Description("WV.trunkKg.Description", Localize = true)]
        [Slider(5f, 500f, 100, NumberFormat = "{0:F0}")]
        public float stallionTrunkKg = Built.TrunkKg;

        [Name("WV.cameraX.Name", Localize = true)]
        [Description("WV.cameraX.Description", Localize = true)]
        [Slider(-0.8f, 0.8f, NumberFormat = "{0:F2}")]
        public float stallionCameraX = 0f;

        [Name("WV.cameraY.Name", Localize = true)]
        [Description("WV.cameraY.Description", Localize = true)]
        [Slider(-0.4f, 0.4f, NumberFormat = "{0:F2}")]
        public float stallionCameraY = 0f;

        [Name("WV.cameraZ.Name", Localize = true)]
        [Description("WV.cameraZ.Description", Localize = true)]
        [Slider(-0.6f, 0.6f, NumberFormat = "{0:F2}")]
        public float stallionCameraZ = 0f;

        [Name("WV.engineSize.Name", Localize = true)]
        [Description("WV.engineSize.Description", Localize = true)]
        [Slider(0.8f, 1.4f, NumberFormat = "{0:F2}")]
        public float stallionEngineSize = Built.StallionSize;

        [Name("WV.engineHeight.Name", Localize = true)]
        [Description("WV.engineHeight.Description", Localize = true)]
        [Slider(-0.3f, 0.3f, NumberFormat = "{0:F2}")]
        public float stallionEngineHeight = 0f;

        [Name("WV.engineForward.Name", Localize = true)]
        [Description("WV.engineForward.Description", Localize = true)]
        [Slider(-0.3f, 0.3f, NumberFormat = "{0:F2}")]
        public float stallionEngineForward = 0f;

        [Name("WV.vehicleVolume.Name", Localize = true)]
        [Description("WV.vehicleVolume.Description", Localize = true)]
        [Slider(0f, 3f, NumberFormat = "{0:F2}")]
        public float stallionVolume = 1f;

        [Name("WV.steeringSpeed.Name", Localize = true)]
        [Description("WV.steeringSpeed.Description", Localize = true)]
        [Slider(0.2f, 3f, NumberFormat = "{0:F2}")]
        public float stallionSteeringSpeed = 1f;

        [Name("WV.kmPerLiter.Name", Localize = true)]
        [Description("WV.kmPerLiter.Description", Localize = true)]
        [Slider(3f, 30f)]
        public float stallionKmPerLiter = Built.KmPerLiter;

        [TLD.TinyJSON.Exclude]
        [Name("WV.stormbird.Name", Localize = true)]
        [Description("WV.panelOwn.Description", Localize = true)]
        [Choice("WV.panel.Closed", "WV.panel.Open", Localize = true)]
        public bool panelStormbird = false;

        [Name("WV.inGame.Name", Localize = true)]
        [Description("WV.stormbird.Description", Localize = true)]
        public bool stormbird = true;

        [Name("WV.topSpeed.Name", Localize = true)]
        [Description("WV.topSpeed.Description", Localize = true)]
        [Slider(30f, 200f, 171, NumberFormat = "{0:F0}")]
        public float stormbirdTopSpeed = Built.StormbirdTop;

        [Name("WV.trunkKg.Name", Localize = true)]
        [Description("WV.trunkKg.Description", Localize = true)]
        [Slider(5f, 500f, 100, NumberFormat = "{0:F0}")]
        public float stormbirdTrunkKg = Built.TrunkKg;

        [Name("WV.cameraX.Name", Localize = true)]
        [Description("WV.cameraX.Description", Localize = true)]
        [Slider(-0.8f, 0.8f, NumberFormat = "{0:F2}")]
        public float stormbirdCameraX = 0f;

        [Name("WV.cameraY.Name", Localize = true)]
        [Description("WV.cameraY.Description", Localize = true)]
        [Slider(-0.4f, 0.4f, NumberFormat = "{0:F2}")]
        public float stormbirdCameraY = 0f;

        [Name("WV.cameraZ.Name", Localize = true)]
        [Description("WV.cameraZ.Description", Localize = true)]
        [Slider(-0.6f, 0.6f, NumberFormat = "{0:F2}")]
        public float stormbirdCameraZ = 0f;

        [Name("WV.engineSize.Name", Localize = true)]
        [Description("WV.engineSize.Description", Localize = true)]
        [Slider(0.8f, 1.4f, NumberFormat = "{0:F2}")]
        public float stormbirdEngineSize = Built.StormbirdSize;

        [Name("WV.engineHeight.Name", Localize = true)]
        [Description("WV.engineHeight.Description", Localize = true)]
        [Slider(-0.3f, 0.3f, NumberFormat = "{0:F2}")]
        public float stormbirdEngineHeight = 0f;

        [Name("WV.engineForward.Name", Localize = true)]
        [Description("WV.engineForward.Description", Localize = true)]
        [Slider(-0.3f, 0.3f, NumberFormat = "{0:F2}")]
        public float stormbirdEngineForward = 0f;

        [Name("WV.vehicleVolume.Name", Localize = true)]
        [Description("WV.vehicleVolume.Description", Localize = true)]
        [Slider(0f, 3f, NumberFormat = "{0:F2}")]
        public float stormbirdVolume = 1f;

        [Name("WV.steeringSpeed.Name", Localize = true)]
        [Description("WV.steeringSpeed.Description", Localize = true)]
        [Slider(0.2f, 3f, NumberFormat = "{0:F2}")]
        public float stormbirdSteeringSpeed = 1f;

        [Name("WV.kmPerLiter.Name", Localize = true)]
        [Description("WV.kmPerLiter.Description", Localize = true)]
        [Slider(3f, 30f)]
        public float stormbirdKmPerLiter = Built.KmPerLiter;

        [TLD.TinyJSON.Exclude]
        [Name("WV.wagon.Name", Localize = true)]
        [Description("WV.panelOwn.Description", Localize = true)]
        [Choice("WV.panel.Closed", "WV.panel.Open", Localize = true)]
        public bool panelWagon = false;

        [Name("WV.inGame.Name", Localize = true)]
        [Description("WV.wagon.Description", Localize = true)]
        public bool wagon = true;

        [Name("WV.topSpeed.Name", Localize = true)]
        [Description("WV.topSpeed.Description", Localize = true)]
        [Slider(30f, 200f, 171, NumberFormat = "{0:F0}")]
        public float wagonTopSpeed = Built.WagonTop;

        [Name("WV.trunkKg.Name", Localize = true)]
        [Description("WV.trunkKg.Description", Localize = true)]
        [Slider(5f, 500f, 100, NumberFormat = "{0:F0}")]
        public float wagonTrunkKg = Built.TrunkKg;

        [Name("WV.cameraX.Name", Localize = true)]
        [Description("WV.cameraX.Description", Localize = true)]
        [Slider(-0.8f, 0.8f, NumberFormat = "{0:F2}")]
        public float wagonCameraX = 0f;

        [Name("WV.cameraY.Name", Localize = true)]
        [Description("WV.cameraY.Description", Localize = true)]
        [Slider(-0.4f, 0.4f, NumberFormat = "{0:F2}")]
        public float wagonCameraY = 0f;

        [Name("WV.cameraZ.Name", Localize = true)]
        [Description("WV.cameraZ.Description", Localize = true)]
        [Slider(-0.6f, 0.6f, NumberFormat = "{0:F2}")]
        public float wagonCameraZ = 0f;

        [Name("WV.engineSize.Name", Localize = true)]
        [Description("WV.engineSize.Description", Localize = true)]
        [Slider(0.8f, 1.4f, NumberFormat = "{0:F2}")]
        public float wagonEngineSize = Built.WagonSize;

        [Name("WV.engineHeight.Name", Localize = true)]
        [Description("WV.engineHeight.Description", Localize = true)]
        [Slider(-0.3f, 0.3f, NumberFormat = "{0:F2}")]
        public float wagonEngineHeight = 0f;

        [Name("WV.engineForward.Name", Localize = true)]
        [Description("WV.engineForward.Description", Localize = true)]
        [Slider(-0.3f, 0.3f, NumberFormat = "{0:F2}")]
        public float wagonEngineForward = 0f;

        [Name("WV.vehicleVolume.Name", Localize = true)]
        [Description("WV.vehicleVolume.Description", Localize = true)]
        [Slider(0f, 3f, NumberFormat = "{0:F2}")]
        public float wagonVolume = 1f;

        [Name("WV.steeringSpeed.Name", Localize = true)]
        [Description("WV.steeringSpeed.Description", Localize = true)]
        [Slider(0.2f, 3f, NumberFormat = "{0:F2}")]
        public float wagonSteeringSpeed = 1f;

        [Name("WV.kmPerLiter.Name", Localize = true)]
        [Description("WV.kmPerLiter.Description", Localize = true)]
        [Slider(3f, 30f)]
        public float wagonKmPerLiter = Built.KmPerLiter;

        [TLD.TinyJSON.Exclude]
        [Name("WV.haul.Name", Localize = true)]
        [Description("WV.panelHaul.Description", Localize = true)]
        [Choice("WV.panel.Closed", "WV.panel.Open", Localize = true)]
        public bool panelHaul = false;

        [Name("WV.inGame.Name", Localize = true)]
        [Description("WV.haul.Description", Localize = true)]
        public bool haul = true;

        [Name("WV.haulKg.Name", Localize = true)]
        [Description("WV.haulKg.Description", Localize = true)]
        [Slider(5f, 500f, 100, NumberFormat = "{0:F0}")]
        public float haulTrunkKg = Built.HaulKg;

        // ------------------------------------------------------------------ for all of them, by subject

        [Section("WV.sec.general", Localize = true)]
        [TLD.TinyJSON.Exclude]
        [Name("WV.panelKeys.Name", Localize = true)]
        [Description("WV.panelKeys.Description", Localize = true)]
        [Choice("WV.panel.Closed", "WV.panel.Open", Localize = true)]
        public bool panelKeys = false;

        [Name("WV.menuKey.Name", Localize = true)]
        [Description("WV.menuKey.Description", Localize = true)]
        public KeyCode menuKey = KeyCode.F2;

        [Name("WV.hoodKey.Name", Localize = true)]
        [Description("WV.hoodKey.Description", Localize = true)]
        public KeyCode hoodKey = KeyCode.H;

        [Name("WV.garageKey.Name", Localize = true)]
        [Description("WV.garageKey.Description", Localize = true)]
        public KeyCode garageKey = KeyCode.F3;

        [Name("WV.pumpKey.Name", Localize = true)]
        [Description("WV.pumpKey.Description", Localize = true)]
        public KeyCode pumpKey = KeyCode.G;

        [Name("WV.domeKey.Name", Localize = true)]
        [Description("WV.domeKey.Description", Localize = true)]
        public KeyCode domeKey = KeyCode.L;

        [Name("WV.gearUpKey.Name", Localize = true)]
        [Description("WV.gearUpKey.Description", Localize = true)]
        public KeyCode gearUpKey = KeyCode.UpArrow;

        [Name("WV.gearDownKey.Name", Localize = true)]
        [Description("WV.gearDownKey.Description", Localize = true)]
        public KeyCode gearDownKey = KeyCode.DownArrow;

        [TLD.TinyJSON.Exclude]
        [Name("WV.panelSound.Name", Localize = true)]
        [Description("WV.panelSound.Description", Localize = true)]
        [Choice("WV.panel.Closed", "WV.panel.Open", Localize = true)]
        public bool panelSound = false;

        [Name("WV.sound.Name", Localize = true)]
        [Description("WV.sound.Description", Localize = true)]
        public bool sound = true;

        [Name("WV.engineVolume.Name", Localize = true)]
        [Description("WV.engineVolume.Description", Localize = true)]
        [Slider(0f, 1f, NumberFormat = "{0:F2}")]
        public float engineVolume = 0.3035965f;

        [Name("WV.acVolume.Name", Localize = true)]
        [Description("WV.acVolume.Description", Localize = true)]
        [Slider(0f, 0.6f, NumberFormat = "{0:F2}")]
        public float acVolume = 0.0550745f;

        [TLD.TinyJSON.Exclude]
        [Name("WV.panelDriving.Name", Localize = true)]
        [Description("WV.panelDriving.Description", Localize = true)]
        [Choice("WV.panel.Closed", "WV.panel.Open", Localize = true)]
        public bool panelDriving = false;

        [Name("WV.gearbox.Name", Localize = true)]
        [Description("WV.gearbox.Description", Localize = true)]
        [Choice("WV.gearbox.Manual", "WV.gearbox.Automatic", Localize = true)]
        public int gearbox = 0;

        [Name("WV.speedUnit.Name", Localize = true)]
        [Description("WV.speedUnit.Description", Localize = true)]
        [Choice("km/h", "mph")]
        public int speedUnit = 0;

        [Name("WV.gearOnScreen.Name", Localize = true)]
        [Description("WV.gearOnScreen.Description", Localize = true)]
        public bool gearOnScreen = false;

        [Name("WV.vehicleFov.Name", Localize = true)]
        [Description("WV.vehicleFov.Description", Localize = true)]
        [Slider(-15f, 40f, 56)]
        public float vehicleFov = 0.99999905f;

        [Name("WV.suspension.Name", Localize = true)]
        [Description("WV.suspension.Description", Localize = true)]
        public bool suspension = true;

        [Name("WV.hillPenalty.Name", Localize = true)]
        [Description("WV.hillPenalty.Description", Localize = true)]
        [Slider(0f, 2f)]
        public float hillPenalty = 1f;

        [Name("WV.carRoadBoost.Name", Localize = true)]
        [Description("WV.carRoadBoost.Description", Localize = true)]
        [Slider(1f, 1.6f, NumberFormat = "{0:F2}")]
        public float carRoadBoost = 1.3f;

        [Name("WV.carOffroad.Name", Localize = true)]
        [Description("WV.carOffroad.Description", Localize = true)]
        [Slider(0.3f, 1f, NumberFormat = "{0:F2}")]
        public float carOffroad = 0.6f;

        [Name("WV.runOver.Name", Localize = true)]
        [Description("WV.runOver.Description", Localize = true)]
        public bool runOver = true;

        [Name("WV.startOnSit.Name", Localize = true)]
        [Description("WV.startOnSit.Description", Localize = true)]
        public bool startOnSit = false;

        [Name("WV.carTrunkButton.Name", Localize = true)]
        [Description("WV.carTrunkButton.Description", Localize = true)]
        public bool carTrunkButton = true;

        [Name("WV.driveOthers.Name", Localize = true)]
        [Description("WV.driveOthers.Description", Localize = true)]
        public bool driveOthers = false;

        [TLD.TinyJSON.Exclude]
        [Name("WV.panelParts.Name", Localize = true)]
        [Description("WV.panelParts.Description", Localize = true)]
        [Choice("WV.panel.Closed", "WV.panel.Open", Localize = true)]
        public bool panelParts = false;

        [Name("WV.wear.Name", Localize = true)]
        [Description("WV.wear.Description", Localize = true)]
        [Choice("WV.wear.Brutal", "WV.wear.Hard", "WV.wear.Normal", "WV.wear.Easy", "WV.wear.VeryEasy", "WV.wear.NoWear", Localize = true)]
        public int wear = 2;

        [Name("WV.easyMode.Name", Localize = true)]
        [Description("WV.easyMode.Description", Localize = true)]
        public bool easyMode = false;

        [TLD.TinyJSON.Exclude]
        [Name("WV.panelFuel.Name", Localize = true)]
        [Description("WV.panelFuel.Description", Localize = true)]
        [Choice("WV.panel.Closed", "WV.panel.Open", Localize = true)]
        public bool panelFuel = false;

        [Name("WV.jerryAtPumps.Name", Localize = true)]
        [Description("WV.jerryAtPumps.Description", Localize = true)]
        public bool jerryAtPumps = true;

        [Name("WV.limitedFuel.Name", Localize = true)]
        [Description("WV.limitedFuel.Description", Localize = true)]
        public bool limitedFuel = false;

        [Name("WV.stationLiters.Name", Localize = true)]
        [Description("WV.stationLiters.Description", Localize = true)]
        [Slider(50f, 2000f, 40, NumberFormat = "{0:F0}")]
        public float stationLiters = 400f;

        [Name("WV.pumpsAurora.Name", Localize = true)]
        [Description("WV.pumpsAurora.Description", Localize = true)]
        public bool pumpsAurora = false;

        [Name("WV.auroraOnly.Name", Localize = true)]
        [Description("WV.auroraOnly.Description", Localize = true)]
        public bool auroraOnly = false;

        [TLD.TinyJSON.Exclude]
        [Name("WV.panelScreen.Name", Localize = true)]
        [Description("WV.panelScreen.Description", Localize = true)]
        [Choice("WV.panel.Closed", "WV.panel.Open", Localize = true)]
        public bool panelScreen = false;

        [Name("WV.lowResources.Name", Localize = true)]
        [Description("WV.lowResources.Description", Localize = true)]
        public bool lowResources = false;

        [Name("WV.removeBlur.Name", Localize = true)]
        [Description("WV.removeBlur.Description", Localize = true)]
        public bool removeBlur = false;

        [TLD.TinyJSON.Exclude]
        [Name("WV.panelDebug.Name", Localize = true)]
        [Description("WV.panelDebug.Description", Localize = true)]
        [Choice("WV.panel.Closed", "WV.panel.Open", Localize = true)]
        public bool panelDebug = false;

        [Name("WV.debugMode.Name", Localize = true)]
        [Description("WV.debugMode.Description", Localize = true)]
        public bool debugMode = false;

        // only with debug mode on

        [Name("WV.dashboardKey.Name", Localize = true)]
        [Description("WV.dashboardKey.Description", Localize = true)]
        public KeyCode dashboardKey = KeyCode.F6;

        [Name("WV.generateKey.Name", Localize = true)]
        [Description("WV.generateKey.Description", Localize = true)]
        public KeyCode generateKey = KeyCode.F7;

        [Name("WV.useFuel.Name", Localize = true)]
        [Description("WV.useFuel.Description", Localize = true)]
        public bool useFuel = true;

        [Name("WV.requireBattery.Name", Localize = true)]
        [Description("WV.requireBattery.Description", Localize = true)]
        public bool requireBattery = true;

        [Name("WV.batteryDrain.Name", Localize = true)]
        [Description("WV.batteryDrain.Description", Localize = true)]
        [Slider(0f, 10f)]
        public float batteryDrain = 2f;

        [Name("WV.batteryRecharge.Name", Localize = true)]
        [Description("WV.batteryRecharge.Description", Localize = true)]
        [Slider(0f, 10f)]
        public float batteryRecharge = 2f;

        [Name("WV.acTemp.Name", Localize = true)]
        [Description("WV.acTemp.Description", Localize = true)]
        [Slider(0f, 25f)]
        public float acTemp = 10f;

        [Name("WV.partsInventory.Name", Localize = true)]
        [Description("WV.partsInventory.Description", Localize = true)]
        public bool partsInventory = true;

        [Name("WV.partsSize.Name", Localize = true)]
        [Description("WV.partsSize.Description", Localize = true)]
        [Slider(0.5f, 3f, NumberFormat = "{0:F2}")]
        public float partsSize = 1f;

        [Name("WV.inspectionSize.Name", Localize = true)]
        [Description("WV.inspectionSize.Description", Localize = true)]
        [Slider(0.1f, 1.5f, NumberFormat = "{0:F2}")]
        public float inspectionSize = 0.991702f;

        static readonly FieldInfo[] all = typeof(Options).GetFields(BindingFlags.Instance | BindingFlags.Public);
        public static bool IsPanel(FieldInfo f) { return f.Name.StartsWith("panel", StringComparison.Ordinal); }

        /// <summary>What decides which lines are there, in one number.</summary>
        public int Shape()
        {
            return (panelTruck ? 1 : 0) | (panelCar ? 2 : 0) | (panelBus ? 4 : 0) | (panelCadwell ? 8 : 0) | (panelOldfield ? 16 : 0) | (panelFoster ? 32 : 0)
                 | (panelKeys ? 64 : 0) | (panelSound ? 128 : 0) | (panelDriving ? 256 : 0) | (panelParts ? 512 : 0) | (panelFuel ? 1024 : 0) | (panelScreen ? 2048 : 0)
                 | (panelDebug ? 4096 : 0) | (debugMode ? 8192 : 0) | (panelSunday ? 16384 : 0) | (panelFosterG1 ? 32768 : 0) | (panelHaul ? 65536 : 0) | (panelMenzer ? 131072 : 0) | (panelBrazer ? 262144 : 0) | (panelGustav ? 524288 : 0) | (panelArrow ? 1048576 : 0) | (panelSuburbia ? 2097152 : 0) | (panelStallion ? 4194304 : 0) | (panelStormbird ? 8388608 : 0) | (panelWagon ? 16777216 : 0);
        }

        /// <summary>Shows the lines of the open panels and hides the rest; the ones after debugMode are for debug mode only.</summary>
        public void ShowLines()
        {
            bool open = true, debug = false;
            foreach (FieldInfo f in all)
            {
                if (IsPanel(f)) { open = (bool)f.GetValue(this); continue; }
                try { SetFieldVisible(f, open && (!debug || debugMode)); } catch (Exception) { }
                if (f.Name == "debugMode") debug = true;
            }
            try { RefreshGUI(); } catch (Exception) { }
        }
    }

    /// <summary>The default camera of the first versions, for the files that still have it.</summary>
    internal static class OldCamera
    {
        // default of trucks and cars up to 1.8.2
        const float X = -0.13091224f, Y = 0.0012105405f;
        /// <summary>Is this camera the old default, never adjusted by the player?</summary>
        public static bool Is(float x, float y, float z)
        {
            return Mathf.Abs(x - X) < 0.0001f && Mathf.Abs(y - Y) < 0.0001f && Mathf.Abs(z) < 0.0001f;
        }
    }

    /// <summary>Is there an aurora right now? (cached per frame; false if the game call fails)</summary>
    internal static class AuroraGate
    {
        static int frame = -1;
        static bool value;
        public static bool Active()
        {
            if (frame == Time.frameCount) return value;
            frame = Time.frameCount;
            try
            {
                var am = Il2Cpp.GameManager.GetAuroraManager();
                value = am != null && am.AuroraIsActive();
            }
            catch (Exception) { value = false; }
            return value;
        }
    }

    /// <summary>
    /// Safe access to the options: if ModSettings is not installed, default values are used and the mod keeps working.
    /// (Each read is in a separate method so that, without ModSettings, the failure stays contained.)
    /// </summary>
    internal static class Settings
    {
        static bool exists;

        public static void Start()
        {
            try
            {
                Register();
                exists = true;
            }
            catch (Exception e)
            {
                exists = false;
                MelonLoader.MelonLogger.Warning("Could not create the options page (is the ModSettings mod missing?). Default keys are used: F3 garage, F2 menu. " + e.Message);
            }
        }

        static int shape = -1;
        /// <summary>Every frame: a panel was opened or closed, or debug mode turned on or off (also when the menu is left without applying the changes).</summary>
        public static void Tick() { if (exists) LTick(); }
        [MethodImpl(MethodImplOptions.NoInlining)]
        static void LTick()
        {
            int s = Options.I.Shape();
            if (s == shape) return;
            shape = s;
            Options.I.ShowLines();
        }

        /// <summary>What Mod Options says of one kind of vehicle (what it comes with, without the ModSettings mod).</summary>
        public static Tuning Tune(VehKind kind)
        {
            Tuning t = Built.Of(kind);
            if (exists) LTune(kind, ref t);
            return t;
        }

        // plain arithmetic: Mathf and the constructor of Vector3 are calls into the game, and this is asked several times per frame
        static float In(float x, float a, float b) { return x < a ? a : x > b ? b : x; }
        static void Set(ref Tuning t, float x, float y, float z, float size, float height, float forward, float volume, float speed, float km)
        {
            t.camera.x = In(x, -0.8f, 0.8f); t.camera.y = In(y, -0.4f, 0.4f); t.camera.z = In(z, -0.6f, 0.6f);
            t.engineSize = In(size, 0.5f, 2f); t.engineHeight = In(height, -0.8f, 0.6f); t.engineForward = In(forward, -0.8f, 0.8f);
            t.volume = In(volume, 0f, 3f); t.steeringSpeed = In(speed, 0.2f, 3f); t.kmPerLiter = In(km, 3f, 30f);
        }

        /// <summary>What only the mod's own vehicles have: top speed on the road (km/h) and what fits in the trunk (kg).</summary>
        static void SetOwn(ref Tuning t, float top, float kg) { t.topSpeed = In(top, 30f, 200f); t.trunkKg = In(kg, 5f, 500f); }

        [MethodImpl(MethodImplOptions.NoInlining)]
        static void LTune(VehKind kind, ref Tuning t)
        {
            Options o = Options.I;
            switch (kind)
            {
                case VehKind.Truck:
                    Set(ref t, o.cameraX, o.cameraY, o.cameraZ, o.engineSize, o.engineHeight, o.engineForward, o.truckVolume, o.steeringSpeed, o.kmPerLiter);
                    t.dashboardSize = In(o.dashboardSize, 0.5f, 2f); t.steeringAdjust = o.steeringAdjust;
                    break;
                case VehKind.Car:
                    Set(ref t, o.carCameraX, o.carCameraY, o.carCameraZ, o.carEngineSize, o.carEngineHeight, o.carEngineForward, o.carVolume, o.carSteeringSpeed, o.carKmPerLiter);
                    t.dashboardSize = In(o.carDashboardSize, 0.5f, 2f); t.steeringAdjust = o.carSteeringAdjust;
                    break;
                case VehKind.Bus:
                    Set(ref t, o.busCameraX, o.busCameraY, o.busCameraZ, o.busEngineSize, o.busEngineHeight, o.busEngineForward, o.busVolume, o.busSteeringSpeed, o.busKmPerLiter);
                    t.dashboardSize = In(o.busDashboardSize, 0.5f, 2f); t.steeringAdjust = o.busSteeringAdjust;
                    break;
                case VehKind.Cadwell:
                    Set(ref t, o.cadwellCameraX, o.cadwellCameraY, o.cadwellCameraZ, o.cadwellEngineSize, o.cadwellEngineHeight, o.cadwellEngineForward, o.cadwellVolume, o.cadwellSteeringSpeed, o.cadwellKmPerLiter);
                    SetOwn(ref t, o.cadwellTopSpeed, o.cadwellTrunkKg);
                    break;
                case VehKind.Oldfield:
                    Set(ref t, o.oldfieldCameraX, o.oldfieldCameraY, o.oldfieldCameraZ, o.oldfieldEngineSize, o.oldfieldEngineHeight, o.oldfieldEngineForward, o.oldfieldVolume, o.oldfieldSteeringSpeed, o.oldfieldKmPerLiter);
                    SetOwn(ref t, o.oldfieldTopSpeed, o.oldfieldTrunkKg);
                    break;
                case VehKind.Foster:
                    Set(ref t, o.fosterCameraX, o.fosterCameraY, o.fosterCameraZ, o.fosterEngineSize, o.fosterEngineHeight, o.fosterEngineForward, o.fosterVolume, o.fosterSteeringSpeed, o.fosterKmPerLiter);
                    SetOwn(ref t, o.fosterTopSpeed, o.fosterTrunkKg);
                    break;
                case VehKind.Snowmobile:
                    Set(ref t, o.sundayCameraX, o.sundayCameraY, o.sundayCameraZ, o.sundayEngineSize, o.sundayEngineHeight, o.sundayEngineForward, o.sundayVolume, o.sundaySteeringSpeed, o.sundayKmPerLiter);
                    SetOwn(ref t, o.sundayTopSpeed, o.sundayTrunkKg);
                    break;
                case VehKind.FosterG1:
                    Set(ref t, o.fosterG1CameraX, o.fosterG1CameraY, o.fosterG1CameraZ, o.fosterG1EngineSize, o.fosterG1EngineHeight, o.fosterG1EngineForward, o.fosterG1Volume, o.fosterG1SteeringSpeed, o.fosterG1KmPerLiter);
                    SetOwn(ref t, o.fosterG1TopSpeed, o.fosterG1TrunkKg);
                    break;
                case VehKind.Wagon:
                    Set(ref t, o.wagonCameraX, o.wagonCameraY, o.wagonCameraZ, o.wagonEngineSize, o.wagonEngineHeight, o.wagonEngineForward, o.wagonVolume, o.wagonSteeringSpeed, o.wagonKmPerLiter);
                    SetOwn(ref t, o.wagonTopSpeed, o.wagonTrunkKg);
                    break;
                case VehKind.Stormbird:
                    Set(ref t, o.stormbirdCameraX, o.stormbirdCameraY, o.stormbirdCameraZ, o.stormbirdEngineSize, o.stormbirdEngineHeight, o.stormbirdEngineForward, o.stormbirdVolume, o.stormbirdSteeringSpeed, o.stormbirdKmPerLiter);
                    SetOwn(ref t, o.stormbirdTopSpeed, o.stormbirdTrunkKg);
                    break;
                case VehKind.Stallion:
                    Set(ref t, o.stallionCameraX, o.stallionCameraY, o.stallionCameraZ, o.stallionEngineSize, o.stallionEngineHeight, o.stallionEngineForward, o.stallionVolume, o.stallionSteeringSpeed, o.stallionKmPerLiter);
                    SetOwn(ref t, o.stallionTopSpeed, o.stallionTrunkKg);
                    break;
                case VehKind.Suburbia:
                    Set(ref t, o.suburbiaCameraX, o.suburbiaCameraY, o.suburbiaCameraZ, o.suburbiaEngineSize, o.suburbiaEngineHeight, o.suburbiaEngineForward, o.suburbiaVolume, o.suburbiaSteeringSpeed, o.suburbiaKmPerLiter);
                    SetOwn(ref t, o.suburbiaTopSpeed, o.suburbiaTrunkKg);
                    break;
                case VehKind.Arrow:
                    Set(ref t, o.arrowCameraX, o.arrowCameraY, o.arrowCameraZ, o.arrowEngineSize, o.arrowEngineHeight, o.arrowEngineForward, o.arrowVolume, o.arrowSteeringSpeed, o.arrowKmPerLiter);
                    SetOwn(ref t, o.arrowTopSpeed, o.arrowTrunkKg);
                    break;
                case VehKind.Gustav:
                    Set(ref t, o.gustavCameraX, o.gustavCameraY, o.gustavCameraZ, o.gustavEngineSize, o.gustavEngineHeight, o.gustavEngineForward, o.gustavVolume, o.gustavSteeringSpeed, o.gustavKmPerLiter);
                    SetOwn(ref t, o.gustavTopSpeed, o.gustavTrunkKg);
                    break;
                case VehKind.Brazer:
                    Set(ref t, o.brazerCameraX, o.brazerCameraY, o.brazerCameraZ, o.brazerEngineSize, o.brazerEngineHeight, o.brazerEngineForward, o.brazerVolume, o.brazerSteeringSpeed, o.brazerKmPerLiter);
                    SetOwn(ref t, o.brazerTopSpeed, o.brazerTrunkKg);
                    break;
                case VehKind.Menzer:
                    Set(ref t, o.menzerCameraX, o.menzerCameraY, o.menzerCameraZ, o.menzerEngineSize, o.menzerEngineHeight, o.menzerEngineForward, o.menzerVolume, o.menzerSteeringSpeed, o.menzerKmPerLiter);
                    SetOwn(ref t, o.menzerTopSpeed, o.menzerTrunkKg);
                    break;
                case VehKind.Haul:
                    t.trunkKg = In(o.haulTrunkKg, 5f, 500f);
                    break;
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)] static bool LDbg() { return Options.I.debugMode; }
        [MethodImpl(MethodImplOptions.NoInlining)] static int LWear() { return Options.I.wear; }
        [MethodImpl(MethodImplOptions.NoInlining)] static bool LCOther() { return Options.I.driveOthers; }
        [MethodImpl(MethodImplOptions.NoInlining)] static bool LCad() { return Options.I.cadwell; }
        [MethodImpl(MethodImplOptions.NoInlining)] static bool LOld() { return Options.I.oldfield; }
        [MethodImpl(MethodImplOptions.NoInlining)] static bool LFos() { return Options.I.foster; }
        [MethodImpl(MethodImplOptions.NoInlining)] static bool LSun() { return Options.I.sunday; }
        [MethodImpl(MethodImplOptions.NoInlining)] static bool LGone() { return Options.I.fosterG1; }
        [MethodImpl(MethodImplOptions.NoInlining)] static bool LMenzer() { return Options.I.menzer; }
        [MethodImpl(MethodImplOptions.NoInlining)] static bool LBrazer() { return Options.I.brazer; }
        [MethodImpl(MethodImplOptions.NoInlining)] static bool LGustav() { return Options.I.gustav; }
        [MethodImpl(MethodImplOptions.NoInlining)] static bool LArrow() { return Options.I.arrow; }
        [MethodImpl(MethodImplOptions.NoInlining)] static bool LSuburbia() { return Options.I.suburbia; }
        [MethodImpl(MethodImplOptions.NoInlining)] static bool LStallion() { return Options.I.stallion; }
        [MethodImpl(MethodImplOptions.NoInlining)] static bool LStormbird() { return Options.I.stormbird; }
        [MethodImpl(MethodImplOptions.NoInlining)] static bool LWagon() { return Options.I.wagon; }
        [MethodImpl(MethodImplOptions.NoInlining)] static bool LHaul() { return Options.I.haul; }

        /// <summary>Is debug mode on? (without ModSettings: off)</summary>
        public static bool Debug() { return exists && LDbg(); }
        /// <summary>The Cadwell Golden 1970: 0 = not in the game, 1 = in it (as the mod comes).</summary>
        public static int Cadwell() { return !exists || LCad() ? 1 : 0; }
        /// <summary>The Oldfield Dynamo 1961: 0 = not in the game, 1 = in it (as the mod comes).</summary>
        public static int Oldfield() { return !exists || LOld() ? 1 : 0; }
        /// <summary>The Foster Nebula 1964: 0 = not in the game, 1 = in it (as the mod comes).</summary>
        public static int Foster() { return !exists || LFos() ? 1 : 0; }
        /// <summary>The Sykoo Sunday Snowmobile 1990: 0 = not in the game, 1 = in it (as the mod comes).</summary>
        public static int Sykoo() { return !exists || LSun() ? 1 : 0; }
        /// <summary>The Foster G1 1948: 0 = not in the game, 1 = in it (as the mod comes).</summary>
        public static int FosterG1() { return !exists || LGone() ? 1 : 0; }
        /// <summary>The Menzer Denz 420top: 0 = not in the game, 1 = in it (as the mod comes).</summary>
        public static int Menzer() { return !exists || LMenzer() ? 1 : 0; }
        /// <summary>The Caprolet Brazer K7 4x4: 0 = not in the game, 1 = in it (as the mod comes).</summary>
        public static int Brazer() { return !exists || LBrazer() ? 1 : 0; }
        /// <summary>The Caprolet Gustav Deluxe 1955: 0 = not in the game, 1 = in it (as the mod comes).</summary>
        public static int Gustav() { return !exists || LGustav() ? 1 : 0; }
        /// <summary>The Dorge Arrow 1970: 0 = not in the game, 1 = in it (as the mod comes).</summary>
        public static int Arrow() { return !exists || LArrow() ? 1 : 0; }
        /// <summary>The Caprolet Suburbia 4x4 1994: 0 = not in the game, 1 = in it (as the mod comes).</summary>
        public static int Suburbia() { return !exists || LSuburbia() ? 1 : 0; }
        /// <summary>The Foster Stallion LX 1987: 0 = not in the game, 1 = in it (as the mod comes).</summary>
        public static int Stallion() { return !exists || LStallion() ? 1 : 0; }
        /// <summary>The Foster Stormbird Super 1989: 0 = not in the game, 1 = in it (as the mod comes).</summary>
        public static int Stormbird() { return !exists || LStormbird() ? 1 : 0; }
        /// <summary>The Menzer Denz 300 Wagon 1982: 0 = not in the game, 1 = in it (as the mod comes).</summary>
        public static int Wagon() { return !exists || LWagon() ? 1 : 0; }
        /// <summary>The Last Resort cargo trailer: 0 = not in the game, 1 = in it (as the mod comes).</summary>
        public static int Haul() { return !exists || LHaul() ? 1 : 0; }
        /// <summary>% of condition each part loses every 10 km (default 1).</summary>
        public static float WearPer10Km()
        {
            int d = exists ? LWear() : 2;
            switch (d) { case 0: return 4f; case 1: return 2f; case 2: return 1f; case 3: return 0.5f; case 4: return 0.25f; default: return 0f; }
        }
        /// <summary>Can vehicles other than the trucks be driven? (experimental, off by default)</summary>
        public static bool DriveOther() { return exists && LCOther(); }
        /// <summary>Text language of the mod: Spanish if the game is in Spanish, English otherwise (follows the game's language).</summary>
        public static bool English() { return !LocalizationManager.IsSpanish(); }

        /// <summary>Old (Spanish) option names -> new names. The saved settings file is updated so nobody loses their options.</summary>
        static readonly string[,] OldKeys =
        {
            { "idioma", "language" },
            { "desgaste", "wear" },
            { "teclaMenu", "menuKey" },
            { "teclaCapo", "hoodKey" },
            { "sonido", "sound" },
            { "volumenMotor", "engineVolume" },
            { "volumenAire", "acVolume" },
            { "conducirOtros", "driveOthers" },
            { "quitarDesenfoque", "removeBlur" },
            { "arrancarAlSentarse", "startOnSit" },
            { "modoDebug", "debugMode" },
            { "alturaMotor", "engineHeight" },
            { "tamanoMotor", "engineSize" },
            { "teclaTablero", "dashboardKey" },
            { "tamanoTablero", "dashboardSize" },
            { "usarCombustible", "useFuel" },
            { "kmPorLitro", "kmPerLiter" },
            { "bateriaGasto", "batteryDrain" },
            { "bateriaRecarga", "batteryRecharge" },
            { "tempAire", "acTemp" },
            { "teclaGenerar", "generateKey" },
            { "piezasInventario", "partsInventory" },
            { "tamanoPiezas", "partsSize" },
            { "tamanoInspeccion", "inspectionSize" },
            { "camaraX", "cameraX" },
            { "camaraY", "cameraY" },
            { "camaraZ", "cameraZ" },
            { "exigirBateria", "requireBattery" },
            { "velVolante", "steeringSpeed" },
            { "ajusteVolante", "steeringAdjust" }
        };

        static void MigrateOptionsFile()
        {
            try
            {
                string root = System.IO.Directory.GetCurrentDirectory();
                foreach (string dirName in new[] { "Mods", "UserData" })
                {
                    string dir = System.IO.Path.Combine(root, dirName);
                    if (!System.IO.Directory.Exists(dir)) continue;
                    foreach (string f in System.IO.Directory.GetFiles(dir, "*.json", System.IO.SearchOption.AllDirectories))
                    {
                        string t = System.IO.File.ReadAllText(f);
                        if (t.IndexOf("\"teclaMenu\"", StringComparison.Ordinal) < 0 || t.IndexOf("\"teclaMod\"", StringComparison.Ordinal) < 0) continue;
                        for (int i = 0; i < OldKeys.GetLength(0); i++) t = t.Replace("\"" + OldKeys[i, 0] + "\"", "\"" + OldKeys[i, 1] + "\"");
                        System.IO.File.WriteAllText(f, t);
                        MelonLoader.MelonLogger.Msg("[Options] settings migrated to the new names: " + f);
                    }
                }
            }
            catch (Exception) { }
        }

        /// <summary>A settings file saved by an older version keeps the old default camera: it gets the new one, unless the player had adjusted it.</summary>
        [MethodImpl(MethodImplOptions.NoInlining)]
        static void UpdateOldCamera()
        {
            try
            {
                var o = Options.I;
                bool truck = OldCamera.Is(o.cameraX, o.cameraY, o.cameraZ), car = OldCamera.Is(o.carCameraX, o.carCameraY, o.carCameraZ);
                if (!truck && !car) return;
                if (truck) { o.cameraX = Built.TruckX; o.cameraY = Built.TruckY; }
                if (car) { o.carCameraX = Built.CarX; o.carCameraY = Built.CarY; }
                o.Save();
                MelonLoader.MelonLogger.Msg("[Options] driver camera updated to the new default:" + (truck ? " truck" : "") + (car ? " car" : ""));
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Options] could not update the camera: " + e.Message); }
        }

        /// <summary>Was the settings file saved by a version (up to 1.8.39) where the adjustments of the vehicles only counted with debug mode on?</summary>
        static bool SavedBeforePanels()
        {
            try
            {
                string f = System.IO.Path.Combine(MelonLoader.Utils.MelonEnvironment.ModsDirectory, "WorkingVehicles.json");
                return System.IO.File.Exists(f) && System.IO.File.ReadAllText(f).IndexOf("\"truckVolume\"", StringComparison.Ordinal) < 0;
            }
            catch (Exception) { return false; }
        }

        /// <summary>Those files can hold numbers that never did anything (defaults of old versions): with debug mode off, they get what the mod comes with.</summary>
        [MethodImpl(MethodImplOptions.NoInlining)]
        static void ResetUnusedAdjustments()
        {
            var o = Options.I;
            if (o.debugMode) return;
            Tuning t = Built.Of(VehKind.Truck), c = Built.Of(VehKind.Car), b = Built.Of(VehKind.Bus);
            o.cameraX = t.camera.x; o.cameraY = t.camera.y; o.cameraZ = t.camera.z; o.engineSize = t.engineSize; o.engineHeight = t.engineHeight;
            o.dashboardSize = t.dashboardSize; o.steeringSpeed = t.steeringSpeed; o.steeringAdjust = t.steeringAdjust; o.kmPerLiter = t.kmPerLiter;
            o.carCameraX = c.camera.x; o.carCameraY = c.camera.y; o.carCameraZ = c.camera.z; o.carEngineSize = c.engineSize; o.carEngineHeight = c.engineHeight;
            o.carDashboardSize = c.dashboardSize; o.carSteeringSpeed = c.steeringSpeed; o.carSteeringAdjust = c.steeringAdjust; o.carKmPerLiter = c.kmPerLiter;
            o.busCameraX = b.camera.x; o.busCameraY = b.camera.y; o.busCameraZ = b.camera.z; o.busEngineSize = b.engineSize; o.busEngineHeight = b.engineHeight; o.busEngineForward = b.engineForward;
            o.busDashboardSize = b.dashboardSize;
            o.Save();
            MelonLoader.MelonLogger.Msg("[Options] settings file of an older version: the vehicles' adjustments, which now work without debug mode, start from what the mod comes with");
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        static void Register()
        {
            MigrateOptionsFile();
            bool old = SavedBeforePanels();
            Options.I = new Options();
            if (old) ResetUnusedAdjustments();
            UpdateOldCamera();
            try { OptionsPage.Install(); } catch (Exception e) { MelonLoader.MelonLogger.Warning("[Options] the panels work without their finishing touches: " + e.Message); }
            Options.I.AddToModSettings("Working Vehicles");
            shape = Options.I.Shape();
            Options.I.ShowLines();
        }

        [MethodImpl(MethodImplOptions.NoInlining)] static KeyCode LGarage() { return Options.I.garageKey; }
        [MethodImpl(MethodImplOptions.NoInlining)] static KeyCode LMenu() { return Options.I.menuKey; }
        [MethodImpl(MethodImplOptions.NoInlining)] static bool LSound() { return Options.I.sound; }
        [MethodImpl(MethodImplOptions.NoInlining)] static float LVol() { return Options.I.engineVolume; }
        [MethodImpl(MethodImplOptions.NoInlining)] static KeyCode LHood() { return Options.I.hoodKey; }
        [MethodImpl(MethodImplOptions.NoInlining)] static bool LExi() { return Options.I.requireBattery; }
        [MethodImpl(MethodImplOptions.NoInlining)] static bool LDes() { return Options.I.removeBlur; }
        [MethodImpl(MethodImplOptions.NoInlining)] static KeyCode LGen() { return Options.I.generateKey; }
        [MethodImpl(MethodImplOptions.NoInlining)] static bool LPInv() { return Options.I.partsInventory; }
        [MethodImpl(MethodImplOptions.NoInlining)] static float LTP() { return Options.I.partsSize; }
        [MethodImpl(MethodImplOptions.NoInlining)] static float LTI() { return Options.I.inspectionSize; }
        [MethodImpl(MethodImplOptions.NoInlining)] static KeyCode LTab() { return Options.I.dashboardKey; }
        [MethodImpl(MethodImplOptions.NoInlining)] static float LVA() { return Options.I.acVolume; }
        [MethodImpl(MethodImplOptions.NoInlining)] static float LTurboVol() { return Options.I.turboVolume; }
        [MethodImpl(MethodImplOptions.NoInlining)] static bool LUC() { return Options.I.useFuel; }
        [MethodImpl(MethodImplOptions.NoInlining)] static float LBG() { return Options.I.batteryDrain; }
        [MethodImpl(MethodImplOptions.NoInlining)] static float LBR() { return Options.I.batteryRecharge; }
        [MethodImpl(MethodImplOptions.NoInlining)] static float LTA() { return Options.I.acTemp; }
        [MethodImpl(MethodImplOptions.NoInlining)] static bool LStarter() { return Options.I.startOnSit; }
        [MethodImpl(MethodImplOptions.NoInlining)] static float LFov() { return Options.I.vehicleFov; }
        [MethodImpl(MethodImplOptions.NoInlining)] static bool LJerry() { return Options.I.jerryAtPumps; }
        [MethodImpl(MethodImplOptions.NoInlining)] static bool LCarTrunk() { return Options.I.carTrunkButton; }
        [MethodImpl(MethodImplOptions.NoInlining)] static bool LLowRes() { return Options.I.lowResources; }
        [MethodImpl(MethodImplOptions.NoInlining)] static bool LEasy() { return Options.I.easyMode; }
        [MethodImpl(MethodImplOptions.NoInlining)] static KeyCode LPumpKey() { return Options.I.pumpKey; }
        [MethodImpl(MethodImplOptions.NoInlining)] static bool LAurora() { return Options.I.auroraOnly; }
        [MethodImpl(MethodImplOptions.NoInlining)] static bool LPumpsAurora() { return Options.I.pumpsAurora; }
        [MethodImpl(MethodImplOptions.NoInlining)] static float LHill() { return Options.I.hillPenalty; }
        [MethodImpl(MethodImplOptions.NoInlining)] static int LGearbox() { return Options.I.gearbox; }
        [MethodImpl(MethodImplOptions.NoInlining)] static int LSpeedUnit() { return Options.I.speedUnit; }
        [MethodImpl(MethodImplOptions.NoInlining)] static KeyCode LGearUp() { return Options.I.gearUpKey; }
        [MethodImpl(MethodImplOptions.NoInlining)] static KeyCode LGearDown() { return Options.I.gearDownKey; }
        [MethodImpl(MethodImplOptions.NoInlining)] static bool LGearHud() { return Options.I.gearOnScreen; }
        [MethodImpl(MethodImplOptions.NoInlining)] static float LRoadBoost() { return Options.I.carRoadBoost; }
        [MethodImpl(MethodImplOptions.NoInlining)] static float LOffroad() { return Options.I.carOffroad; }
        [MethodImpl(MethodImplOptions.NoInlining)] static bool LRunOver() { return Options.I.runOver; }
        [MethodImpl(MethodImplOptions.NoInlining)] static bool LSusp() { return Options.I.suspension; }
        [MethodImpl(MethodImplOptions.NoInlining)] static bool LLimFuel() { return Options.I.limitedFuel; }
        [MethodImpl(MethodImplOptions.NoInlining)] static float LStLiters() { return Options.I.stationLiters; }
        [MethodImpl(MethodImplOptions.NoInlining)] static KeyCode LDome() { return Options.I.domeKey; }

        public static KeyCode KeyGarage() { return exists ? LGarage() : KeyCode.F3; }
        public static KeyCode KeyMenu() { return exists ? LMenu() : KeyCode.F2; }
        public static bool Sound() { return exists ? LSound() : true; }
        public static float VolumeEngine() { return exists ? LVol() : 0.3035965f; }
        public static KeyCode KeyHood() { return exists ? LHood() : KeyCode.H; }
        public static bool RequireBattery() { return Debug() ? LExi() : true; }
        public static bool RemoveBlur() { return exists ? LDes() : false; }
        public static KeyCode KeyGenerate() { return Debug() ? LGen() : KeyCode.None; }
        public static bool PartsInventory() { return Debug() ? LPInv() : true; }
        public static float SizeParts() { return Debug() ? Mathf.Clamp(LTP(), 0.5f, 3f) : 1f; }
        public static float SizeInspection() { return Debug() ? Mathf.Clamp(LTI(), 0.1f, 1.5f) : 0.991702f; }
        public static KeyCode KeyDashboard() { return Debug() ? LTab() : KeyCode.None; }
        public static float VolumeTurbo() { return exists ? Mathf.Clamp(LTurboVol(), 0f, 3f) : 0.9732895f; }
        public static float VolumeAc() { return exists ? Mathf.Clamp(LVA(), 0f, 0.6f) : 0.0550745f; }
        public static bool UseFuel() { return Debug() ? LUC() : true; }
        public static float BatteryDrain() { return Debug() ? Mathf.Clamp(LBG(), 0f, 10f) : 2f; }
        public static float BatteryRecharge() { return Debug() ? Mathf.Clamp(LBR(), 0f, 10f) : 2f; }
        public static float TempAc() { return Debug() ? Mathf.Clamp(LTA(), 0f, 25f) : 10f; }
        public static bool JerryAtPumps() { return exists ? LJerry() : true; }
        /// <summary>Key that turns the gas stations on (one search for pumps around the player).</summary>
        public static KeyCode KeyPumps() { return exists ? LPumpKey() : KeyCode.G; }
        public static bool CarTrunkButton() { return exists ? LCarTrunk() : true; }
        /// <summary>Low-resource mode: the background scans run much less often (for weak computers).</summary>
        public static bool LowResources() { return exists ? LLowRes() : false; }
        /// <summary>Easy mode: engine parts come off and go on from the engine menu, without the bolts (as before 1.4.0).</summary>
        public static bool EasyMode() { return exists && LEasy(); }
        /// <summary>Multiplier for the interval of the background scans.</summary>
        public static float ScanScale() { return LowResources() ? 5f : 1f; }
        /// <summary>Vehicles only work during an aurora (option).</summary>
        public static bool AuroraOnly() { return exists && LAurora(); }
        /// <summary>The fuel pumps only work during an aurora (option).</summary>
        public static bool PumpsAuroraOnly() { return exists && LPumpsAurora(); }
        /// <summary>How much uphill slopes slow the vehicle down: 0 = not at all, 1 = normal, 2 = a lot.</summary>
        public static float HillPenalty() { return exists ? Mathf.Clamp(LHill(), 0f, 2f) : 1f; }
        /// <summary>The speed dials in miles per hour.</summary>
        public static bool Mph() { return exists && LSpeedUnit() == 1; }
        public static bool AutomaticGearbox() { return exists && LGearbox() == 1; }
        public static KeyCode KeyGearUp() { return exists ? LGearUp() : KeyCode.UpArrow; }
        public static KeyCode KeyGearDown() { return exists ? LGearDown() : KeyCode.DownArrow; }
        public static bool GearHud() { return exists && LGearHud(); }
        /// <summary>Top speed factor of cars on the road (the truck keeps its base speed).</summary>
        public static float CarRoadBoost() { return exists ? Mathf.Clamp(LRoadBoost(), 1f, 1.6f) : 1.3f; }
        /// <summary>Top speed factor of cars off the road (snow, terrain...).</summary>
        public static float CarOffroad() { return exists ? Mathf.Clamp(LOffroad(), 0.3f, 1f) : 0.6f; }
        /// <summary>Animals die when the vehicle hits them at speed.</summary>
        public static bool RunOver() { return !exists || LRunOver(); }
        /// <summary>Spring suspension while driving (off: the body sticks to the ground as before 1.8.12).</summary>
        public static bool Suspension() { return !exists || LSusp(); }
        /// <summary>Degrees added to the field of view while seated in a vehicle (0 = the game's own).</summary>
        public static float FovOffset() { return exists ? Mathf.Clamp(Mathf.Round(LFov()), -15f, 40f) : 1f; }
        /// <summary>Gas stations have a limited amount of fuel (off: infinite).</summary>
        public static bool LimitedFuel() { return exists && LLimFuel(); }
        /// <summary>Liters each gas station starts with when the fuel is limited.</summary>
        public static float StationLiters() { return exists ? Mathf.Clamp(LStLiters(), 50f, 2000f) : 400f; }
        /// <summary>Key of the dome light (inside the vehicle).</summary>
        public static KeyCode KeyDome() { return exists ? LDome() : KeyCode.L; }

        /// <summary>Text with the values really used for a vehicle (for the log).</summary>
        public static string Describe(VehKind kind)
        {
            var ci = System.Globalization.CultureInfo.InvariantCulture;
            Tuning t = Tune(kind);
            return kind.ToString().ToUpperInvariant() + " settings in use: camera=(" + t.camera.x.ToString("R", ci) + ", " + t.camera.y.ToString("R", ci) + ", " + t.camera.z.ToString("R", ci)
                + ") engine size=" + t.engineSize.ToString("R", ci) + " height=" + t.engineHeight.ToString("R", ci) + " forward=" + t.engineForward.ToString("R", ci) + " volume=" + t.volume.ToString("R", ci)
                + " dashboard=" + t.dashboardSize.ToString("R", ci) + " steering speed=" + t.steeringSpeed.ToString("R", ci) + " adjust=" + t.steeringAdjust.ToString("R", ci) + " km per liter=" + t.kmPerLiter.ToString("R", ci)
                + (t.topSpeed > 0f ? " top speed=" + t.topSpeed.ToString("R", ci) : "") + (t.trunkKg > 0f ? " trunk kg=" + t.trunkKg.ToString("R", ci) : "");
        }
        public static bool StartOnSit() { return exists ? LStarter() : false; }
    }
}
