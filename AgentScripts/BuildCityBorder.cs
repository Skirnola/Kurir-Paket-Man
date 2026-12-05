using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
public static class BuildCityBorder {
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
  var scene=SceneManager.GetActiveScene();if(scene.name!="KotaKurir"||EditorApplication.isPlaying)throw new Exception("KotaKurir Edit Mode required");if(!File.Exists("Assets/Scenes/KotaKurir.BeforeFogBorder-20261204.unity"))throw new Exception("Backup missing");
  if(GameObject.Find("City Border - Fog Skyline and Barriers")!=null)throw new Exception("Border already exists");
  AssetDatabase.ImportAsset("Assets/Scenes/KotaKurirBorder/CityBackdropFog.shader",ImportAssetOptions.ForceSynchronousImport);var shader=Shader.Find("KotaKurir/City Backdrop Fog");if(shader==null||!shader.isSupported||ShaderUtil.ShaderHasError(shader))throw new Exception("Backdrop shader must compile");
  var city=GameObject.Find("Kota Kurir Metropolitan City");if(city==null)throw new Exception("City missing");
  var all=city.GetComponentsInChildren<Transform>().Where(t=>PrefabUtility.GetOutermostPrefabInstanceRoot(t.gameObject)==t.gameObject&&Path.GetFileName(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject)).StartsWith("Building")).Select(t=>t.gameObject).ToList();
  string excluded="Assets/Building Asset/Building 10.fbx";
  var targets=all.Where(g=>PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(g)==excluded).ToArray();
  var catalog=AssetDatabase.FindAssets("t:Prefab",new[]{Pack+"Buildings","Assets/Triangularity/ColorfulCity/Prefabs"}).Select(AssetDatabase.GUIDToAssetPath).Where(p=>Path.GetFileName(p).StartsWith("Building")&&!p.Contains("Stadium")).ToArray();
  Undo.IncrementCurrentGroup();int group=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("Add fog city border and replace Building 10");
  var replacements=new List<object>();
  var network=city.transform.Find("04 Swing Network");
  foreach(var old in targets){var oldB=BoundsOf(old);string best=null;double score=double.MaxValue;
   foreach(var path in catalog){var same=all.Where(g=>g!=old&&Family(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(g))==Family(path)).ToArray();float near=same.Length==0?1000:same.Min(g=>Vector2.Distance(new Vector2(BoundsOf(g).center.x,BoundsOf(g).center.z),new Vector2(oldB.center.x,oldB.center.z)));if(near<180)continue;var asset=AssetDatabase.LoadAssetAtPath<GameObject>(path);var b=BoundsOf(asset);float fit=Mathf.Min(oldB.size.x/b.size.x,oldB.size.z/b.size.z)*.96f;double s=Math.Abs(b.size.y*fit-oldB.size.y)+same.Length*2;if(s<score){best=path;score=s;}}
   if(best==null)throw new Exception("No spaced replacement available");
   var replacement=Place(best,old.transform.parent,new Vector3(oldB.center.x,.1f,oldB.center.z),0,0,true);var rb=BoundsOf(replacement);float scale=Mathf.Min(oldB.size.x/rb.size.x,oldB.size.z/rb.size.z)*.96f;replacement.transform.localScale*=scale;rb=BoundsOf(replacement);replacement.transform.position+=new Vector3(oldB.center.x-rb.center.x,.1f-rb.min.y,oldB.center.z-rb.center.z);rb=BoundsOf(replacement);
   foreach(Transform hook in network){bool west=hook.name==old.name+" West Hook"&&Mathf.Abs(hook.position.x-(oldB.min.x-.8f))<.1f&&Mathf.Abs(hook.position.z-oldB.center.z)<.1f;bool east=hook.name==old.name+" East Hook"&&Mathf.Abs(hook.position.x-(oldB.max.x+.8f))<.1f&&Mathf.Abs(hook.position.z-oldB.center.z)<.1f;if(!west&&!east)continue;Undo.RecordObject(hook,"Reconnect replacement building hooks");hook.name=replacement.name+(west?" West Hook":" East Hook");hook.position=new Vector3(west?rb.min.x-.8f:rb.max.x+.8f,rb.max.y+1.2f,rb.center.z);}
   replacements.Add(new{oldAsset=excluded,newAsset=best,center=oldB.center.ToString()});all.Remove(old);all.Add(replacement);Undo.RegisterCreatedObjectUndo(replacement,"Building 10 replacement");Undo.DestroyObjectImmediate(old);
  }
  var border=Group("City Border - Fog Skyline and Barriers",null);var ground=Group("01 Extended City Ground",border);var skyline=Group("02 Distant City - Decorative Only",border);var barriers=Group("03 Invisible Play Area Boundary",border);
  Surface("Continuous Horizon Ground - 16km",ground,new Vector3(0,-.26f,0),new Vector3(1600,1,1600),Flat("HorizonGround",new Color(.53f,.54f,.53f)));
  var asphalt=Flat("HorizonRoad",new Color(.24f,.26f,.27f));
  for(int i=-10;i<=10;i++){float axis=i*100;Surface("Distant Road North-South "+i,ground,new Vector3(axis,-.245f,0),new Vector3(1.8f,1,220),asphalt);Surface("Distant Road East-West "+i,ground,new Vector3(0,-.24f,axis),new Vector3(220,1,1.8f),asphalt);}
  var skylineAssets=catalog.Where(p=>p.StartsWith(Pack)&&!p.Contains("Factory")&&!p.Contains("Gas Station")).OrderBy(p=>p).ToArray();var random=new System.Random(1204);int buildings=0;
  for(int x=-11;x<=10;x++)for(int z=-11;z<=10;z++){float px=x*100+50,pz=z*100+50;if(Mathf.Abs(px)<400&&Mathf.Abs(pz)<400)continue;var path=skylineAssets[random.Next(skylineAssets.Length)];float width=34+(float)random.NextDouble()*37;
   var g=Place(path,skyline,new Vector3(px,-.23f,pz),random.Next(4)*90,width,false);g.name="Distant "+g.name;foreach(var collider in g.GetComponentsInChildren<Collider>())UnityEngine.Object.DestroyImmediate(collider);foreach(var r in g.GetComponentsInChildren<Renderer>()){r.sharedMaterials=r.sharedMaterials.Select(Backdrop).ToArray();r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;}buildings++;
  }
  // All walls are plain colliders, with no renderer. Side walls extend below ground and above the ceiling.
  Barrier("West Boundary",barriers,new Vector3(-362,275,0),new Vector3(4,650,732));Barrier("East Boundary",barriers,new Vector3(362,275,0),new Vector3(4,650,732));
  Barrier("South Boundary",barriers,new Vector3(0,275,-362),new Vector3(732,650,4));Barrier("North Boundary",barriers,new Vector3(0,275,362),new Vector3(732,650,4));Barrier("High Altitude Ceiling - 500m",barriers,new Vector3(0,502,0),new Vector3(732,4,732));
  // Linear scene fog and world-position haze blend both the streets and the high skyline into the horizon.
  var settings=new SerializedObject(Unsupported.GetRenderSettings());Undo.RecordObject(settings.targetObject,"City atmosphere");RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Linear;RenderSettings.fogStartDistance=180;RenderSettings.fogEndDistance=1300;RenderSettings.fogColor=haze;
  var cam=Camera.main;Undo.RecordObject(cam,"Fog horizon camera");cam.backgroundColor=haze;cam.clearFlags=CameraClearFlags.SolidColor;cam.farClipPlane=2400;
  Undo.RegisterCreatedObjectUndo(border.gameObject,"Fog skyline and invisible barriers");Undo.CollapseUndoOperations(group);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
  Directory.CreateDirectory("Reports");File.WriteAllText("Reports/KotaKurir-fog-border.json",Newtonsoft.Json.JsonConvert.SerializeObject(new{replacements,backdropBuildings=buildings,barriers=5,playableHalfExtent=360,ceilingHeight=500,fogStart=180,fogEnd=1300,worldHazeStart=380,worldHazeEnd=1150},Newtonsoft.Json.Formatting.Indented));
  return Newtonsoft.Json.JsonConvert.SerializeObject(new{replaced=targets.Length,replacements,backdropBuildings=buildings,invisibleBarriers=barriers.childCount,ground="16km x 16km",fog="Linear 180-1300m; border haze 380-1150m"});
 }
}
