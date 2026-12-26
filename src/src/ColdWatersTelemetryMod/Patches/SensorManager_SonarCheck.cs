//using ColdWatersMod;
//using ColdWatersMod.Patches;
//using HarmonyLib;
//using System;

//namespace ColdWatersTelemetryMod.Patches
//{
//    [HarmonyPatch(typeof(SensorManager), "SonarCheck")]
//    // mozno aj metodu ContactDetected
//    public class SensorManager_SonarCheck
//    {

//        [HarmonyPostfix]
//        public static void UpdatePostfix(SensorManager __instance)
//        {
//            /*
//             * 	public float[] signalLastPassiveReading;

//	public float[] sensorLastPassiveReading;

//	public string[] signalFromContactsType;

//	public string[] sensorOfContactsType;

//            signalLastPassiveReading
//            sensorOfContactsType
//            detectedByPlayer

//            */

//            try
//            {
//                JsonBuilder jsonBuilder = new JsonBuilder();
//                jsonBuilder.Add("kid", "sonarData");
//                jsonBuilder.AddArray("signalLastPassiveReading", __instance.sensorLastPassiveReading);
//                jsonBuilder.AddArray("sensorOfContactsType", __instance.sensorOfContactsType);
//                jsonBuilder.AddArray("detectedByPlayer", __instance.detectedByPlayer);

//                PatchLoader.Server.WriteMessage(jsonBuilder.ToJson());
//            }
//            catch (Exception ex)
//            {
//                System.Diagnostics.Debug.WriteLine(string.Format("Error: {0}", ex));
//                LogHelper.LogPatchError(ex, nameof(SensorManager_SonarCheck));
//            }
//        }
//    }
//}
