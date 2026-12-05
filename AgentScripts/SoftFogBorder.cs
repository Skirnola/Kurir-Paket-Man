using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
public static class SoftFogBorder {
 const string Pack="Assets/SimplePoly City - Low Poly Assets/Prefab/";
 const string MatDir="Assets/Scenes/KotaKurirCityMaterials";
 static Dictionary<Material,Material> materials=new Dictionary<Material,Material>();
 static Bounds BoundsOf(GameObject g){var rs=g.GetComponentsInChildren<Renderer>(true);if(rs.Length==0)throw new Exception("No mesh: "+g.name);var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);return b;}
 static Transform Group(string name,Transform parent){var g=new GameObject(name);g.transform.SetParent(parent,false);return g.transform;}
 static Material Compatible(Material source){
  if(source==null)return null;
  if(materials.TryGetValue(source,out var cached))return cached;
  if(source.shader!=null&&source.shader.name.StartsWith("Universal Render Pipeline/")){materials[source]=source;return source;}
  var guid=AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(source));
  var path=MatDir+"/"+source.name.Replace('/','_')+"_"+guid.Substring(0,Math.Min(8,guid.Length))+".mat";
  var m=AssetDatabase.LoadAssetAtPath<Material>(path);
  if(m==null){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));m.name=source.name+" City URP";
   if(source.HasProperty("_MainTex")){m.SetTexture("_BaseMap",source.GetTexture("_MainTex"));m.SetTextureScale("_BaseMap",source.GetTextureScale("_MainTex"));m.SetTextureOffset("_BaseMap",source.GetTextureOffset("_MainTex"));}
   if(source.HasProperty("_Color"))m.SetColor("_BaseColor",source.GetColor("_Color"));
   m.SetFloat("_Smoothness",.12f);m.SetFloat("_Cull",0);AssetDatabase.CreateAsset(m,path);
  }materials[source]=m;return m;
 }
 static GameObject Place(string path,Transform parent,Vector3 pos,float yaw=0,float footprint=0,bool collision=false){
  if(path=="Assets/Building Asset/Building 1.fbx")throw new Exception("Excluded asset");
  var asset=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(asset==null)throw new Exception("Missing asset "+path);
  var g=(GameObject)PrefabUtility.InstantiatePrefab(asset);g.transform.SetParent(parent,false);g.transform.localPosition=Vector3.zero;g.transform.localRotation=Quaternion.Euler(0,yaw,0)*asset.transform.localRotation;
  var b=BoundsOf(g);if(footprint>0){float factor=footprint/Mathf.Max(b.size.x,b.size.z);g.transform.localScale*=factor;b=BoundsOf(g);}
  g.transform.position+=new Vector3(pos.x-b.center.x,pos.y-b.min.y,pos.z-b.center.z);
  foreach(var r in g.GetComponentsInChildren<Renderer>(true)){r.sharedMaterials=r.sharedMaterials.Select(Compatible).ToArray();r.gameObject.isStatic=true;}
  if(collision){foreach(var f in g.GetComponentsInChildren<MeshFilter>(true)){if(f.sharedMesh!=null&&f.GetComponent<Collider>()==null){var c=f.gameObject.AddComponent<MeshCollider>();c.sharedMesh=f.sharedMesh;}}}
  return g;
 }
 static string Family(string path){return System.Text.RegularExpressions.Regex.Replace(Path.GetFileNameWithoutExtension(path),"_color[0-9]+","");}
 static Dictionary<Material,Material> backdropMats=new Dictionary<Material,Material>();
 static Color haze=new Color(.725f,.812f,.816f,1);
 static Material Backdrop(Material source){if(backdropMats.TryGetValue(source,out var found))return found;string guid=AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(source));string path="Assets/Scenes/KotaKurirBorder/"+source.name.Replace('/','_')+"_"+guid.Substring(0,Math.Min(8,guid.Length))+"_Haze.mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=new Material(Shader.Find("KotaKurir/City Backdrop Fog"));m.name=source.name+" Horizon Haze";string tex=source.HasProperty("_BaseMap")?"_BaseMap":"_MainTex";if(source.HasProperty(tex)){m.SetTexture("_BaseMap",source.GetTexture(tex));m.SetTextureScale("_BaseMap",source.GetTextureScale(tex));m.SetTextureOffset("_BaseMap",source.GetTextureOffset(tex));}string col=source.HasProperty("_BaseColor")?"_BaseColor":"_Color";if(source.HasProperty(col))m.SetColor("_BaseColor",source.GetColor(col));m.SetColor("_BorderFogColor",haze);m.SetFloat("_BorderFogStart",380);m.SetFloat("_BorderFogEnd",1150);AssetDatabase.CreateAsset(m,path);}backdropMats[source]=m;return m;}
 static Material Flat(string name,Color color){string path="Assets/Scenes/KotaKurirBorder/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=new Material(Shader.Find("KotaKurir/City Backdrop Fog"));m.name=name;m.SetColor("_BaseColor",color);m.SetColor("_BorderFogColor",haze);m.SetFloat("_BorderFogStart",380);m.SetFloat("_BorderFogEnd",1150);AssetDatabase.CreateAsset(m,path);}return m;}
 static void Surface(string name,Transform parent,Vector3 pos,Vector3 scale,Material mat){var g=GameObject.CreatePrimitive(PrimitiveType.Plane);g.name=name;g.transform.SetParent(parent,false);g.transform.position=pos;g.transform.localScale=scale;UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>());g.GetComponent<Renderer>().sharedMaterial=mat;g.gameObject.isStatic=true;g.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;}
 static void Barrier(string name,Transform parent,Vector3 pos,Vector3 size){var g=new GameObject(name);g.transform.SetParent(parent,false);g.transform.position=pos;var box=g.AddComponent<BoxCollider>();box.size=size;g.isStatic=true;}
 static Dictionary<Material,Material> faint=new Dictionary<Material,Material>();
 static Material Faint(Material source){var baseMat=Backdrop(source);if(faint.TryGetValue(baseMat,out var result))return result;string path=AssetDatabase.GetAssetPath(baseMat).Replace(".mat","_FaintFacade.mat");var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=new Material(baseMat);m.name=baseMat.name+" Faint Facade";AssetDatabase.CreateAsset(m,path);}m.SetFloat("_MinimumFog",.9f);m.SetFloat("_BorderFogStart",330);m.SetFloat("_BorderFogEnd",450);EditorUtility.SetDirty(m);faint[baseMat]=m;return m;}
 public static string Run(){
  var scene=SceneManager.GetActiveScene();if(EditorApplication.isPlaying||scene.name!="KotaKurir")throw new Exception("KotaKurir Edit Mode required");if(!File.Exists("Assets/Scenes/KotaKurir.BeforeSoftFogBorder-20261204.unity"))throw new Exception("Backup missing");
  AssetDatabase.ImportAsset("Assets/Scenes/KotaKurirBorder/CityBackdropFog.shader",ImportAssetOptions.ForceSynchronousImport);if(ShaderUtil.ShaderHasError(Shader.Find("KotaKurir/City Backdrop Fog")))throw new Exception("Shader compile error");
  var root=GameObject.Find("City Border - Compact Extension and Edge Fog").transform;var extension=root.Find("01 Compact City Extension");var old=extension.Find("Matching Scale Buildings - Outside Play Boundary");if(old==null)throw new Exception("Original border buildings missing");
  var city=GameObject.Find("Kota Kurir Metropolitan City");var districtRoot=city.transform.Find("02 Neighborhoods and Parks");
  var sourceBlocks=districtRoot.Cast<Transform>().Where(t=>t.Cast<Transform>().Count(g=>g.name.StartsWith("Building"))==4).Where(t=>t.Cast<Transform>().Where(g=>g.name.StartsWith("Building")).All(g=>BoundsOf(g.gameObject).size.y<=25)).ToArray();
  var existing=city.GetComponentsInChildren<Transform>().Where(t=>PrefabUtility.GetOutermostPrefabInstanceRoot(t.gameObject)==t.gameObject&&t.name.StartsWith("Building")).Select(t=>new{family=Family(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject)),pos=BoundsOf(t.gameObject).center}).ToList();
  Undo.IncrementCurrentGroup();int group=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("Small copied city blocks behind dense border fog");var newRoot=Group("Copied Low-Rise City Blocks - Faint Fog Silhouettes",extension);var used=new Dictionary<string,int>();var copies=new List<object>();float maxHeight=0,maxWidth=0;int count=0;
  for(int bx=-4;bx<=4;bx++)for(int bz=-4;bz<=4;bz++){
   if(Mathf.Abs(bx)<4&&Mathf.Abs(bz)<4)continue;var center=new Vector3(bx*100,0,bz*100);Transform best=null;double bestScore=double.MinValue;
   foreach(var source in sourceBlocks){var gs=source.Cast<Transform>().Where(t=>t.name.StartsWith("Building")).ToArray();var sc=new Vector3(gs.Average(t=>BoundsOf(t.gameObject).center.x),0,gs.Average(t=>BoundsOf(t.gameObject).center.z));float near=10000;
    foreach(var t in gs){var path=PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject);var target=BoundsOf(t.gameObject).center+center-sc;var same=existing.Where(e=>e.family==Family(path)).ToArray();if(same.Length>0)near=Mathf.Min(near,same.Min(e=>Vector2.Distance(new Vector2(e.pos.x,e.pos.z),new Vector2(target.x,target.z))));}
    int uses=used.TryGetValue(source.name,out var n)?n:0;double score=near-uses*30;if(score>bestScore){best=source;bestScore=score;}
   }
   var originals=best.Cast<Transform>().Where(t=>t.name.StartsWith("Building")).ToArray();var sourceCenter=new Vector3(originals.Average(t=>BoundsOf(t.gameObject).center.x),0,originals.Average(t=>BoundsOf(t.gameObject).center.z));var block=Group("Copy of "+best.name+" at "+bx+","+bz,newRoot);
   foreach(var t in originals){var path=PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject);var sourceBounds=BoundsOf(t.gameObject);var target=sourceBounds.center+center-sourceCenter;var g=Place(path,block,new Vector3(target.x,.1f,target.z),0,0,false);g.transform.localScale=t.localScale;g.transform.rotation=t.rotation;var b=BoundsOf(g);g.transform.position+=new Vector3(target.x-b.center.x,.1f-b.min.y,target.z-b.center.z);b=BoundsOf(g);
    foreach(var c in g.GetComponentsInChildren<Collider>())UnityEngine.Object.DestroyImmediate(c);foreach(var r in g.GetComponentsInChildren<Renderer>()){r.sharedMaterials=r.sharedMaterials.Select(Faint).ToArray();r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;}
    maxHeight=Mathf.Max(maxHeight,b.size.y);maxWidth=Mathf.Max(maxWidth,Mathf.Max(b.size.x,b.size.z));existing.Add(new{family=Family(path),pos=b.center});count++;
   }
   used[best.name]=(used.TryGetValue(best.name,out var usedCount)?usedCount:0)+1;copies.Add(new{source=best.name,target=center.ToString()});
  }
  Undo.DestroyObjectImmediate(old.gameObject);Undo.RegisterCreatedObjectUndo(newRoot.gameObject,"Small faint city blocks");Undo.CollapseUndoOperations(group);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
  File.WriteAllText("Reports/KotaKurir-soft-border.json",Newtonsoft.Json.JsonConvert.SerializeObject(new{sourceBlocks=sourceBlocks.Select(t=>t.name),copies,maxHeight,maxWidth,minimumHaze=.9f,buildings=count},Newtonsoft.Json.Formatting.Indented));
  return Newtonsoft.Json.JsonConvert.SerializeObject(new{copiedBlocks=copies.Count,buildings=count,maxHeight,maxWidth,minimumBuildingFog="90%",maximumBuildingVisibility="10%",sourceBlocks=used,originalCityChanged=false});
 }
}
