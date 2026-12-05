using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
public static class FinishCity {
 static Bounds B(GameObject g){var r=g.GetComponentsInChildren<Renderer>();var b=r[0].bounds;foreach(var x in r)b.Encapsulate(x.bounds);return b;}
 public static string Run(){
 var root=GameObject.Find("Kota Kurir Expanded City");var network=root.transform.Find("04 Swing Network");var hooks=network.Cast<Transform>().ToArray();int fixedCount=0;
 foreach(var t in root.GetComponentsInChildren<Transform>()){
  var path=PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject);if(!path.StartsWith("Assets/Building Asset/")||PrefabUtility.GetNearestPrefabInstanceRoot(t.gameObject)!=t.gameObject)continue;
  var old=B(t.gameObject);float yaw=t.eulerAngles.y;var asset=AssetDatabase.LoadAssetAtPath<GameObject>(path);t.rotation=Quaternion.Euler(0,yaw,0)*asset.transform.localRotation;var b=B(t.gameObject);t.localScale*=19/Mathf.Max(b.size.x,b.size.z);b=B(t.gameObject);t.position+=new Vector3(old.center.x-b.center.x,.1f-b.min.y,old.center.z-b.center.z);b=B(t.gameObject);
  foreach(var h in hooks){if(h.name==t.name+" West Hook"&&Mathf.Abs(h.position.z-old.center.z)<.01f&&Mathf.Abs(h.position.x-(old.min.x-.8f))<.01f)h.position=new Vector3(b.min.x-.8f,Mathf.Min(b.max.y+1.2f,30),b.center.z);if(h.name==t.name+" East Hook"&&Mathf.Abs(h.position.z-old.center.z)<.01f&&Mathf.Abs(h.position.x-(old.max.x+.8f))<.01f)h.position=new Vector3(b.max.x+.8f,Mathf.Min(b.max.y+1.2f,30),b.center.z);}
  fixedCount++;
 }
 // Give every street swing point a visible structural support from the requested asset pack.
 var poles=new GameObject("06 Boulevard Swing Lamps").transform;poles.SetParent(root.transform,false);
 var lampAsset=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/SimplePoly City - Low Poly Assets/Prefab/Props/Props_Street Light.prefab");
 var sourceMat=root.GetComponentsInChildren<Renderer>().First(r=>r.name.Contains("Street Light")).sharedMaterials;
 foreach(var h in hooks.Where(h=>h.name.Contains("Street Hook"))){
  var p=(GameObject)PrefabUtility.InstantiatePrefab(lampAsset);p.transform.SetParent(poles,false);p.transform.localScale*=2.5f;p.transform.position=new Vector3(h.position.x,.2f,h.position.z);var b=B(p);p.transform.position+=new Vector3(h.position.x-b.center.x,.2f-b.min.y,h.position.z-b.center.z);b=B(p);
  foreach(var r in p.GetComponentsInChildren<Renderer>()){r.sharedMaterials=sourceMat;r.gameObject.isStatic=true;}
  foreach(var f in p.GetComponentsInChildren<MeshFilter>()){if(f.sharedMesh!=null&&f.GetComponent<Collider>()==null)f.gameObject.AddComponent<MeshCollider>().sharedMesh=f.sharedMesh;}
  h.position=new Vector3(b.center.x,b.max.y+.8f,b.center.z);
 }
 // The road surface is above the original plane: keep the solid collision surface flush with it.
 foreach(var t in root.transform.Find("01 Connected Road Grid").Cast<Transform>()){
  var box=t.GetComponent<BoxCollider>();if(box==null)continue;var b=B(t.gameObject);var top=b.max.y;box.center=t.InverseTransformPoint(new Vector3(b.center.x,top-.15f,b.center.z));
 }
 EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());return "Upright custom buildings: "+fixedCount+"; visible street swing supports: "+poles.childCount;
 }
}
