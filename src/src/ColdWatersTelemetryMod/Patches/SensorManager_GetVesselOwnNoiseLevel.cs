using ColdWatersMod;
using ColdWatersMod.Patches;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Remoting.Messaging;
using System.Text;

namespace ColdWatersTelemetryMod.Patches
{
    [HarmonyPatch(typeof(SensorManager), "GetVesselOwnNoiseLevel")]
    public class SensorManager_GetVesselOwnNoiseLevel
    {
        private static float noise = -500000.0f;

        [HarmonyPostfix]
        public static void UpdatePostfix(SensorManager __instance, ref float __result, Vessel activeVessel)
        {
            if (activeVessel.playercontrolled)
            {
                if (noise != __result)
                {
                    noise = __result;
                    try
                    {
                        JsonBuilder jsonBuilder = new JsonBuilder();
                        jsonBuilder.Add("kid", "ownNoiseLevel");
                        jsonBuilder.Add("value", __result);
                        jsonBuilder.Add("ambientNoise", __instance.currentOceanAmbientNoise);

                        PatchLoader.Server.WriteMessage(jsonBuilder.ToJson());
                    }
                    catch (Exception ex)
                    {
                        LogHelper.LogPatchError(ex, nameof(PlayerFunctions_PlayerMessage));
                    }
                }
            }
        }
    }
}
