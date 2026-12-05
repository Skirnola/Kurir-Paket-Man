using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
public static class AuditCityOverlap {
 public class Item {public GameObject go;public string name,path,kind; public Bounds bounds;}
 public class Pair {public string a,b,kindA,kindB;public string aCenter,bCenter,overlap;}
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
 public static string Run(){if(EditorApplication.isPlaying)throw new Exception("Use Edit Mode");var items=Items();var pairs=new List<Pair>();for(int i=0;i<items.Count;i++)for(int j=i+1;j<items.Count;j++){var a=items[i];var b=items[j];if(!Broad(a.bounds,b.bounds,out var overlap))continue;pairs.Add(new Pair{a=a.name,b=b.name,kindA=a.kind,kindB=b.kind,aCenter=a.bounds.center.ToString(),bCenter=b.bounds.center.ToString(),overlap=overlap.ToString()});}
  Directory.CreateDirectory("Reports");File.WriteAllText("Reports/KotaKurir-overlap-broadphase.json",Newtonsoft.Json.JsonConvert.SerializeObject(pairs,Newtonsoft.Json.Formatting.Indented));
  return Newtonsoft.Json.JsonConvert.SerializeObject(new{assets=items.Count,candidates=pairs.Count,types=pairs.GroupBy(p=>p.kindA+" / "+p.kindB).Select(g=>new{pair=g.Key,count=g.Count()}).OrderByDescending(g=>g.count),samples=pairs.Take(25)});
 }
}


