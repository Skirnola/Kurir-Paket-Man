using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
public static class ClearCityOverlaps {
 public class Item {public GameObject go;public string name,path,kind; public Bounds bounds;}
 public class Pair {public string a,b,kindA,kindB;public string aCenter,bCenter,overlap;public int aId,bId;}
 public static List<Item> Items(){
  var root=GameObject.Find("Kota Kurir Metropolitan City");if(root==null)throw new Exception("City not found");var list=new List<Item>();
  foreach(var t in root.GetComponentsInChildren<Transform>()){
   if(PrefabUtility.GetOutermostPrefabInstanceRoot(t.gameObject)!=t.gameObject)continue;
   var path=PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject);var n=Path.GetFileNameWithoutExtension(path);
   if(n.StartsWith("Road")||n.Contains("Grass Tile"))continue;
   var rs=t.GetComponentsInChildren<MeshRenderer>().Where(r=>r.enabled&&r.gameObject.activeInHierarchy).ToArray();if(rs.Length==0)continue;var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);
   string kind=n.StartsWith("Building")?"building":n.Contains("Tree")?"tree":n.Contains("Street Light")?"lamp":n.Contains("Roof")?"roof":n.Contains("Vehicle")?"vehicle":n.Contains("Bus Stop")?"bus stop":"prop";
   list.Add(new Item{go=t.gameObject,name=t.name,path=path,kind=kind,bounds=b});
  }return list;
 }
 public static bool Broad(Bounds a,Bounds b,out Vector3 overlap){overlap=Vector3.Min(a.max,b.max)-Vector3.Max(a.min,b.min);return overlap.x>.015f&&overlap.y>.015f&&overlap.z>.015f;}
 static bool Intersects(Bounds a,Bounds b,float clearance=0){a.Expand(new Vector3(clearance*2,0,clearance*2));return Broad(a,b,out var o);}
 static bool Fixed(Item i){return i.kind=="building"||i.kind=="lamp"||i.kind=="roof";}
 static bool Free(Item item,Vector3 offset,List<Item> all){var b=item.bounds;b.center+=offset;
  float cx=Mathf.Round(item.bounds.center.x/100)*100,cz=Mathf.Round(item.bounds.center.z/100)*100;
  // Ground decorations stay inside their current block, clear of the road carriageway.
  if(b.min.x<cx-39.5f||b.max.x>cx+39.5f||b.min.z<cz-39.5f||b.max.z>cz+39.5f)return false;
  bool park=(Mathf.Abs(cx)==200&&Mathf.Abs(cz)==200)||(cx==0&&cz==0);
  if(park&&(item.path.Contains("Bush")||item.path.Contains("Rock"))){if(Mathf.Abs(b.center.x-cx)<7||Mathf.Abs(b.center.z-cz)<7)return false;}
  foreach(var other in all){if(other==item)continue;if(Intersects(b,other.bounds,.25f))return false;}return true;
 }
 static bool Move(Item item,List<Item> all,List<object> changes){
  for(int radius=1;radius<=32;radius++){
   var offsets=new List<Vector3>();for(int x=-radius;x<=radius;x++)for(int z=-radius;z<=radius;z++){if(Mathf.Abs(x)!=radius&&Mathf.Abs(z)!=radius)continue;offsets.Add(new Vector3(x,0,z));}
   foreach(var delta in offsets.OrderBy(v=>v.sqrMagnitude))if(Free(item,delta,all)){
    Undo.RecordObject(item.go.transform,"Separate overlapping city decorations");var before=item.bounds.center;item.go.transform.position+=delta;item.bounds=new Bounds(item.bounds.center+delta,item.bounds.size);changes.Add(new{asset=item.name,before=before.ToString(),after=item.bounds.center.ToString(),move=delta.ToString()});return true;
   }
  }return false;
 }
 public static string Run(){
  if(EditorApplication.isPlaying||SceneManager.GetActiveScene().name!="KotaKurir")throw new Exception("KotaKurir Edit Mode required");var scene=SceneManager.GetActiveScene();string backup="Assets/Scenes/KotaKurir.BeforeOverlapCleanup-20261204.unity";
  if(File.Exists(backup))throw new Exception("Backup already exists");if(!UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene,backup,true))throw new Exception("Backup failed");
  var items=Items();var changes=new List<object>();int initial=0;for(int i=0;i<items.Count;i++)for(int j=i+1;j<items.Count;j++)if(Broad(items[i].bounds,items[j].bounds,out var overlap))initial++;
  Undo.IncrementCurrentGroup();int group=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("Clear overlapping city decorations");
  for(int pass=0;pass<8;pass++){
   bool conflict=false;
   for(int i=0;i<items.Count;i++)for(int j=i+1;j<items.Count;j++){
    var a=items[i];var b=items[j];if(!Broad(a.bounds,b.bounds,out var overlap))continue;conflict=true;
    var mover=Fixed(a)?b:Fixed(b)?a:a.kind=="tree"?b:b.kind=="tree"?a:a;
    if(Fixed(mover)||!Move(mover,items,changes))throw new Exception("Cannot separate "+a.name+" and "+b.name+" near "+a.bounds.center);
   }if(!conflict)break;
  }
  int remaining=0;for(int i=0;i<items.Count;i++)for(int j=i+1;j<items.Count;j++)if(Broad(items[i].bounds,items[j].bounds,out var overlap))remaining++;
  Undo.CollapseUndoOperations(group);UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
  Directory.CreateDirectory("Reports");File.WriteAllText("Reports/KotaKurir-overlap-cleanup.json",Newtonsoft.Json.JsonConvert.SerializeObject(new{assetsChecked=items.Count,initial,remaining,changes},Newtonsoft.Json.Formatting.Indented));
  return Newtonsoft.Json.JsonConvert.SerializeObject(new{assetsChecked=items.Count,initial,remaining,moves=changes.Count,changes});
 }
}

