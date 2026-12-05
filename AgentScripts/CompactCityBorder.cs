using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
public static class CompactCityBorder {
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
 public static string Run(){
  var scene=SceneManager.GetActiveScene();if(scene.name!="KotaKurir"||EditorApplication.isPlaying)throw new Exception("KotaKurir Edit Mode required");if(!File.Exists("Assets/Scenes/KotaKurir.BeforeCompactBorder-20261204.unity"))throw new Exception("Backup missing");
  var city=GameObject.Find("Kota Kurir Metropolitan City");var border=GameObject.Find("City Border - Fog Skyline and Barriers");if(city==null||border==null)throw new Exception("City or border missing");if(border.transform.Find("01 Compact City Extension")!=null)throw new Exception("Compact border already exists");
  var prototypes=city.GetComponentsInChildren<Transform>().Where(t=>PrefabUtility.GetOutermostPrefabInstanceRoot(t.gameObject)==t.gameObject&&Path.GetFileName(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject)).StartsWith("Building")&&!t.name.Contains("Stadium")).Select(t=>t.gameObject).ToArray();
  var catalog=prototypes.GroupBy(g=>PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(g)).Select(g=>g.First()).ToArray();
  var existing=prototypes.Select(g=>new{family=Family(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(g)),position=BoundsOf(g).center}).ToList();
  Undo.IncrementCurrentGroup();int undo=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("Compact city extension with edge-only fog");
  var extension=Group("01 Compact City Extension",border.transform);var tiles=Group("Matching Road and Pavement Tiles",extension);var buildings=Group("Matching Scale Buildings - Outside Play Boundary",extension);
  // Continue the existing twenty-metre tiles and hundred-metre block spacing by one block per side.
  int tileCount=0;
  for(int x=0;x<46;x++)for(int z=0;z<46;z++){
   float px=-450+x*20,pz=-450+z*20;if(Mathf.Abs(px)<=350&&Mathf.Abs(pz)<=350)continue;
   bool rx=x%5==0,rz=z%5==0;string name=rx&&rz?"Road Intersection_01":rx||rz?"Road Lane_01":"Road Concrete Tile Small";
   var tile=Place(Pack+"Roads/"+name+".prefab",tiles,new Vector3(px,rx||rz?0:.04f,pz),rx||!rz?0:90,20,false);
   foreach(var c in tile.GetComponentsInChildren<Collider>())UnityEngine.Object.DestroyImmediate(c);foreach(var r in tile.GetComponentsInChildren<Renderer>())r.sharedMaterials=r.sharedMaterials.Select(Backdrop).ToArray();tileCount++;
  }
  var slots=new List<Vector3>();for(int bx=-4;bx<=4;bx++)for(int bz=-4;bz<=4;bz++){if(Mathf.Abs(bx)<4&&Mathf.Abs(bz)<4)continue;for(int a=0;a<2;a++)for(int b=0;b<2;b++)slots.Add(new Vector3(bx*100+(a==0?-21:21),.1f,bz*100+(b==0?-21:21)));}
  var random=new System.Random(120412);slots=slots.OrderBy(p=>random.Next()).ToList();float maxWidth=0,maxHeight=0,minSame=10000;
  foreach(var pos in slots){GameObject prototype=null;double best=double.MinValue;
   foreach(var candidate in catalog){string family=Family(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(candidate));var same=existing.Where(e=>e.family==family).ToArray();float nearest=same.Length==0?1000:same.Min(e=>Vector2.Distance(new Vector2(e.position.x,e.position.z),new Vector2(pos.x,pos.z)));if(nearest<180)continue;double score=Math.Min(nearest,450)-same.Length*50+random.NextDouble()*15;if(score>best){prototype=candidate;best=score;}}
   if(prototype==null)throw new Exception("No sufficiently separated prototype at "+pos);
   var path=PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(prototype);var g=Place(path,buildings,pos,0,0,false);g.transform.localScale=prototype.transform.localScale;g.transform.rotation=prototype.transform.rotation;
   var bounds=BoundsOf(g);g.transform.position+=new Vector3(pos.x-bounds.center.x,.1f-bounds.min.y,pos.z-bounds.center.z);bounds=BoundsOf(g);g.name="Extension "+prototype.name;
   foreach(var c in g.GetComponentsInChildren<Collider>())UnityEngine.Object.DestroyImmediate(c);foreach(var r in g.GetComponentsInChildren<Renderer>()){r.sharedMaterials=r.sharedMaterials.Select(Backdrop).ToArray();r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;}
   maxWidth=Mathf.Max(maxWidth,Mathf.Max(bounds.size.x,bounds.size.z));maxHeight=Mathf.Max(maxHeight,bounds.size.y);var fam=Family(path);var repeats=existing.Where(e=>e.family==fam).ToArray();if(repeats.Length>0)minSame=Mathf.Min(minSame,repeats.Min(e=>Vector2.Distance(new Vector2(e.position.x,e.position.z),new Vector2(pos.x,pos.z))));existing.Add(new{family=fam,position=bounds.center});
  }
  // The original city remains clear; world-position fog fades only the short perimeter extension.
  foreach(var guid in AssetDatabase.FindAssets("t:Material",new[]{"Assets/Scenes/KotaKurirBorder"})){var m=AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));if(m.shader.name!="KotaKurir/City Backdrop Fog")continue;m.SetFloat("_BorderFogStart",330);m.SetFloat("_BorderFogEnd",450);EditorUtility.SetDirty(m);}
  var settings=new SerializedObject(Unsupported.GetRenderSettings());Undo.RecordObject(settings.targetObject,"Edge-only fog");RenderSettings.fog=false;
  foreach(var name in new[]{"01 Extended City Ground","02 Distant City - Decorative Only"}){var old=border.transform.Find(name);if(old!=null)Undo.DestroyObjectImmediate(old.gameObject);}
  border.name="City Border - Compact Extension and Edge Fog";Undo.RegisterCreatedObjectUndo(extension.gameObject,"Compact city extension");Undo.CollapseUndoOperations(undo);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
  return Newtonsoft.Json.JsonConvert.SerializeObject(new{extensionPerSide=100,buildings=buildings.childCount,tileCount,maxBuildingFootprint=maxWidth,maxBuildingHeight=maxHeight,minRepeatedFamilyDistance=minSame,fogStart=330,fogFullyOpaqueAt=450,originalCityModified=false,barriers=border.transform.Find("03 Invisible Play Area Boundary").childCount});
 }
}
