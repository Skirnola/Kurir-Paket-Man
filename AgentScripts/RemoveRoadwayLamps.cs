using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
public static class RemoveRoadwayLamps {
 static Bounds BoundsOf(GameObject g){var rs=g.GetComponentsInChildren<Renderer>();var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);return b;}
 static bool InLane(float value){for(int i=0;i<8;i++)if(Mathf.Abs(value-(-350+i*100))<7)return true;return false;}
 public static string Run(){
  var scene=SceneManager.GetActiveScene();if(scene.path!="Assets/Scenes/KotaKurir.unity"||EditorApplication.isPlaying)throw new Exception("KotaKurir Edit Mode required");
  var city=GameObject.Find("Kota Kurir Metropolitan City");var lampRoot=city.transform.Find("05 Boulevard Swing Lamps");var lamps=lampRoot.Cast<Transform>().ToArray();var targets=lamps.Where(t=>InLane(t.position.x)||InLane(t.position.z)).ToArray();var survivors=lamps.Except(targets).ToArray();if(targets.Length!=64||survivors.Length!=448)throw new Exception("Unexpected lamp layout; inspect before editing");
  string backup="SceneBackups/BeforeRoadwayLampRemoval-20261205";Directory.CreateDirectory(backup);EditorSceneManager.SaveScene(scene);if(File.Exists(backup+"/KotaKurir.unity"))throw new Exception("Backup exists");File.Copy(scene.path,backup+"/KotaKurir.unity");File.Copy(scene.path+".meta",backup+"/KotaKurir.unity.meta");
  var removedBounds=targets.Select(t=>BoundsOf(t.gameObject)).ToArray();var network=city.transform.Find("04 Swing Network");var hooks=network.Cast<Transform>().Where(t=>t.name.StartsWith("Street Hook ")&&removedBounds.Any(b=>Vector2.Distance(new Vector2(t.position.x,t.position.z),new Vector2(b.center.x,b.center.z))<.1f)).ToArray();if(hooks.Length!=targets.Length)throw new Exception("Swing support matching failed");
  Undo.IncrementCurrentGroup();int group=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("Remove lamps from intersection traffic lanes");
  var controller=GameObject.Find("Courier Player").GetComponent("CourierController");Undo.RecordObject(controller,"Remove unsupported swing anchors");var so=new SerializedObject(controller);var array=so.FindProperty("swingAnchors");var kept=new List<UnityEngine.Object>();for(int i=0;i<array.arraySize;i++){var obj=array.GetArrayElementAtIndex(i).objectReferenceValue;if(obj!=null&&!hooks.Any(t=>t==obj))kept.Add(obj);}array.arraySize=kept.Count;for(int i=0;i<kept.Count;i++)array.GetArrayElementAtIndex(i).objectReferenceValue=kept[i];so.ApplyModifiedProperties();
  int movedLights=0;var nightLights=GameObject.Find("Night Street Lighting").GetComponentsInChildren<Light>(true);foreach(var light in nightLights){if(!removedBounds.Any(b=>Vector2.Distance(new Vector2(light.transform.position.x,light.transform.position.z),new Vector2(b.center.x,b.center.z))<.1f))continue;var nearest=survivors.OrderBy(t=>Vector2.Distance(new Vector2(BoundsOf(t.gameObject).center.x,BoundsOf(t.gameObject).center.z),new Vector2(light.transform.position.x,light.transform.position.z))).First();var target=BoundsOf(nearest.gameObject);Undo.RecordObject(light.transform,"Move night light to surviving sidewalk lamp");light.transform.position=new Vector3(target.center.x,target.max.y-1,target.center.z);movedLights++;}
  foreach(var hook in hooks)Undo.DestroyObjectImmediate(hook.gameObject);foreach(var lamp in targets)Undo.DestroyObjectImmediate(lamp.gameObject);Undo.CollapseUndoOperations(group);
  int remainingInLane=lampRoot.Cast<Transform>().Count(t=>InLane(t.position.x)||InLane(t.position.z));int missing=0;so.Update();array=so.FindProperty("swingAnchors");for(int i=0;i<array.arraySize;i++)if(array.GetArrayElementAtIndex(i).objectReferenceValue==null)missing++;if(remainingInLane!=0||missing!=0)throw new Exception("Verification failed");
  EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);Directory.CreateDirectory("Reports");var report=new{lampsRemoved=targets.Length,lampsKept=survivors.Length,remainingLampsInTrafficLanes=remainingInLane,unsupportedAnchorsRemoved=hooks.Length,remainingSwingAnchors=kept.Count,missingAnchorReferences=missing,nightLightsMoved=movedLights,backup,saved=!scene.isDirty};File.WriteAllText("Reports/KotaKurir-roadway-lamp-removal.json",Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented));return Newtonsoft.Json.JsonConvert.SerializeObject(report);
 }
}
