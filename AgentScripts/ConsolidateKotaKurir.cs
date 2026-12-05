using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
public static class ConsolidateKotaKurir {
 public static string Run(){
  const string final="Assets/Scenes/KotaKurir.unity";var scene=SceneManager.GetActiveScene();if(EditorApplication.isPlaying||scene.path!=final)throw new Exception("Final scene must be active in Edit Mode");
  var cycle=GameObject.Find("City Day and Night - BOXOPHOBIC").GetComponent<KotaKurirDayNightCycle>();cycle.SetTime(10);EditorUtility.SetDirty(cycle);EditorUtility.SetDirty(RenderSettings.skybox);AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(scene);
  var duplicates=AssetDatabase.FindAssets("t:Scene").Select(AssetDatabase.GUIDToAssetPath).Where(p=>Path.GetFileName(p).StartsWith("KotaKurir",StringComparison.OrdinalIgnoreCase)&&p!=final).ToArray();
  const string archive="SceneBackups/ArchivedKotaKurirVersions-20261204";Directory.CreateDirectory(archive);
  foreach(var path in duplicates){if(!path.StartsWith("Assets/Scenes/KotaKurir.",StringComparison.Ordinal)||!File.Exists(path+".meta"))throw new Exception("Unexpected duplicate path: "+path);foreach(var file in new[]{path,path+".meta"}){var target=archive+"/"+Path.GetFileName(file);if(File.Exists(target))throw new Exception("Archive exists: "+target);File.Copy(file,target,false);if(!File.ReadAllBytes(file).SequenceEqual(File.ReadAllBytes(target)))throw new Exception("Archive verification failed");}}
  foreach(var path in duplicates)if(!AssetDatabase.DeleteAsset(path))throw new Exception("Could not remove duplicate: "+path);
  var builds=EditorBuildSettings.scenes.Where(s=>!duplicates.Contains(s.path)).ToList();if(!builds.Any(s=>s.path==final))builds.Add(new EditorBuildSettingsScene(final,true));else builds.First(s=>s.path==final).enabled=true;EditorBuildSettings.scenes=builds.ToArray();
  var remaining=AssetDatabase.FindAssets("t:Scene").Select(AssetDatabase.GUIDToAssetPath).Where(p=>Path.GetFileName(p).StartsWith("KotaKurir",StringComparison.OrdinalIgnoreCase)).ToArray();if(remaining.Length!=1||remaining[0]!=final)throw new Exception("Expected one final scene");AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(scene);
  Directory.CreateDirectory("Reports");File.WriteAllText("Reports/KotaKurir-final-scenes.json",Newtonsoft.Json.JsonConvert.SerializeObject(new{final,removedFromAssets=duplicates,archive,remaining},Newtonsoft.Json.Formatting.Indented));
  return Newtonsoft.Json.JsonConvert.SerializeObject(new{finalScene=final,duplicatesRemoved=duplicates.Length,archive,remaining,dayNightMinutes=cycle.CycleDurationSeconds/60,currentHour=cycle.TimeOfDay,saved=!scene.isDirty});
 }
}
