using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using Borodar.FarlandSkies.LowPoly;
public static class ConfigureFarlandCity {
 public static string Run(){
  if(EditorApplication.isPlaying||SceneManager.GetActiveScene().name!="KotaKurir")throw new Exception("Edit Mode required");
  var environment=GameObject.Find("City Day and Night - BOXOPHOBIC");if(environment==null)throw new Exception("Old environment missing");
  AssetDatabase.ImportAsset("Assets/Scenes/KotaKurirBorder/Farland_CityHorizon.shader",ImportAssetOptions.ForceSynchronousImport);var shader=Shader.Find("Skybox/Farland Skies/Low Poly - KotaKurir Horizon");if(shader==null||!shader.isSupported||ShaderUtil.ShaderHasError(shader))throw new Exception("Farland shader failed");
  var original=AssetDatabase.LoadAssetAtPath<Material>("Assets/Farland Skies/Low Poly/Skyboxes/LowPolySkybox.mat");var material=new Material(original);material.name="KotaKurir Farland Skies Day Night";material.shader=shader;AssetDatabase.CreateAsset(material,"Assets/Scenes/KotaKurirBorder/KotaKurir_Farland_DayNight.mat");
  var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Farland Skies/Low Poly/Prefabs/SkyboxController.prefab");var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab);PrefabUtility.UnpackPrefabInstance(instance,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);instance.name="Farland Skies Controller";instance.transform.SetParent(environment.transform,false);
  var farland=instance.GetComponent<SkyboxController>();farland.SkyboxMaterial=material;var sun=GameObject.Find("Sun").GetComponent<Light>();var moon=GameObject.Find("Moonlight").GetComponent<Light>();
  var fs=new SerializedObject(farland);fs.FindProperty("_sunLight").objectReferenceValue=sun;fs.FindProperty("_moonLight").objectReferenceValue=moon;fs.FindProperty("_sunFlare").boolValue=false;fs.FindProperty("_moonFlare").boolValue=false;fs.FindProperty("_adjustFogColor").boolValue=false;fs.FindProperty("_sunSize").floatValue=1.25f;fs.FindProperty("_moonSize").floatValue=1.25f;fs.FindProperty("_sunHalo").floatValue=.45f;fs.FindProperty("_moonHalo").floatValue=.3f;fs.FindProperty("_exposure").floatValue=1;fs.ApplyModifiedProperties();
  foreach(Transform child in instance.transform.Cast<Transform>().ToArray())UnityEngine.Object.DestroyImmediate(child.gameObject);
  var cycle=environment.GetComponent<KotaKurirDayNightCycle>();var so=new SerializedObject(cycle);so.FindProperty("skyboxMaterial").objectReferenceValue=material;so.FindProperty("farlandSky").objectReferenceValue=farland;so.FindProperty("timeOfDay").floatValue=8;so.ApplyModifiedProperties();environment.name="City Day and Night - Farland Skies";cycle.SetTime(8);
  var cam=Camera.main;Undo.RecordObject(cam.transform,"Sky and city preview angle");cam.transform.SetPositionAndRotation(new Vector3(200,50,-200),Quaternion.Euler(-6,320,0));cam.fieldOfView=70;
  EditorUtility.SetDirty(material);EditorUtility.SetDirty(cycle);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
  return Newtonsoft.Json.JsonConvert.SerializeObject(new{shader=material.shader.name,sunTexture=material.GetTexture("_SunTex")?.name,moonTexture=material.GetTexture("_MoonTex")?.name,starsTexture=material.GetTexture("_StarsTex")?.name,cloudsTexture=material.GetTexture("_CloudsTex")?.name,sunEnabled=farland.SunEnabled,moonEnabled=farland.MoonEnabled,clock=cycle.TimeOfDay});
 }
}
