using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
public static class ExpandKotaKurir {
 const string Pack="Assets/SimplePoly City - Low Poly Assets/Prefab/";
 const string MatDir="Assets/Scenes/KotaKurirCityMaterials";
 static Dictionary<Material,Material> materials=new Dictionary<Material,Material>();
 static List<Transform> anchors=new List<Transform>();
 static int buildings,roads,props;
 static Transform root,roadRoot,blockRoot,propRoot,anchorRoot;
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
  var g=(GameObject)PrefabUtility.InstantiatePrefab(asset);g.transform.SetParent(parent,false);g.transform.localPosition=Vector3.zero;g.transform.localRotation=Quaternion.Euler(0,yaw,0);
  var b=BoundsOf(g);if(footprint>0){float factor=footprint/Mathf.Max(b.size.x,b.size.z);g.transform.localScale*=factor;b=BoundsOf(g);}
  g.transform.position+=new Vector3(pos.x-b.center.x,pos.y-b.min.y,pos.z-b.center.z);
  foreach(var r in g.GetComponentsInChildren<Renderer>(true)){r.sharedMaterials=r.sharedMaterials.Select(Compatible).ToArray();r.gameObject.isStatic=true;}
  if(collision){foreach(var f in g.GetComponentsInChildren<MeshFilter>(true)){if(f.sharedMesh!=null&&f.GetComponent<Collider>()==null){var c=f.gameObject.AddComponent<MeshCollider>();c.sharedMesh=f.sharedMesh;}}}
  return g;
 }
 static void Floor(string path,Transform parent,Vector3 pos,float size){var g=Place(path,parent,pos,0,size);var b=BoundsOf(g);var c=g.AddComponent<BoxCollider>();c.center=g.transform.InverseTransformPoint(new Vector3(b.center.x,pos.y-.15f,b.center.z));c.size=new Vector3(b.size.x/Mathf.Abs(g.transform.lossyScale.x),.3f/Mathf.Abs(g.transform.lossyScale.y),b.size.z/Mathf.Abs(g.transform.lossyScale.z));}
 static void Prop(string name,Vector3 pos,float yaw=0,float width=0){Place(Pack+name+".prefab",propRoot,pos,yaw,width,true);props++;}
 static void Anchor(Vector3 pos,string name){var a=Group(name,anchorRoot);a.position=pos;anchors.Add(a);}
 static GameObject Building(string path,Transform parent,Vector3 pos,float yaw,float footprint){var g=Place(path,parent,pos,yaw,footprint,true);buildings++;var b=BoundsOf(g);float y=Mathf.Min(b.max.y+1.2f,30f);Anchor(new Vector3(b.min.x-.8f,y,b.center.z),g.name+" West Hook");Anchor(new Vector3(b.max.x+.8f,y,b.center.z),g.name+" East Hook");return g;}
 public static string Run(){
  var scene=SceneManager.GetActiveScene();if(scene.name!="KotaKurir"||EditorApplication.isPlaying)throw new Exception("Must be in KotaKurir Edit Mode");
  if(!File.Exists("SceneBackups/KotaKurir.BeforeExpansion-20261204.unity"))throw new Exception("Backup missing");
  if(GameObject.Find("Kota Kurir Expanded City")!=null)throw new Exception("City already exists");
  var simple=AssetDatabase.FindAssets("t:Prefab",new[]{Pack+"Buildings"}).Select(AssetDatabase.GUIDToAssetPath).OrderBy(p=>p).ToArray();
  var colorful=AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/Triangularity/ColorfulCity/Prefabs"}).Select(AssetDatabase.GUIDToAssetPath).OrderBy(p=>p).ToArray();
  var custom=Enumerable.Range(2,9).Select(i=>"Assets/Building Asset/Building "+i+".fbx").ToArray();
  foreach(var p in simple.Concat(colorful).Concat(custom))if(AssetDatabase.LoadAssetAtPath<GameObject>(p)==null)throw new Exception("Missing "+p);
  if(!AssetDatabase.IsValidFolder(MatDir))AssetDatabase.CreateFolder("Assets/Scenes","KotaKurirCityMaterials");
  Undo.IncrementCurrentGroup();int undo=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("Replace KotaKurir blockout and expand city");
  root=Group("Kota Kurir Expanded City",null);roadRoot=Group("01 Connected Road Grid",root);blockRoot=Group("02 Neighborhoods",root);propRoot=Group("03 Street Life and Trees",root);anchorRoot=Group("04 Swing Network",root);
  for(int ix=0;ix<21;ix++)for(int iz=0;iz<21;iz++){
   float x=-200+ix*20,z=-200+iz*20;bool rx=ix%4==0,rz=iz%4==0;
   if(rx||rz){string name;float yaw=0;
    if(rx&&rz){name="Road Intersection_01";if((ix==0||ix==20)&&(iz==0||iz==20)){name="Road Corner_01";yaw=ix==0?(iz==0?0:90):(iz==0?270:180);}else if(ix==0||ix==20||iz==0||iz==20){name="Road T_Intersection_01";yaw=ix==0?90:ix==20?270:iz==0?0:180;}}
    else{name="Road Lane_01";yaw=rx?0:90;}
    Floor(Pack+"Roads/"+name+".prefab",roadRoot,new Vector3(x,0,z),20);roadRoot.GetChild(roadRoot.childCount-1).Rotate(0,yaw,0,Space.World);roads++;
   }else{Floor(Pack+"Roads/Road Concrete Tile Small.prefab",roadRoot,new Vector3(x,.04f,z),20);}
  }
  var shops=simple.Where(p=>!p.Contains("House")&&!p.Contains("Sky_")&&!p.Contains("Residential")&&!p.Contains("Stadium")&&!p.Contains("Factory")&&!p.Contains("Gas Station")).ToArray();
  var houses=simple.Where(p=>p.Contains("House")).ToArray();var towers=simple.Where(p=>p.Contains("Sky_")||p.Contains("Residential")).ToArray();
  int bIndex=0;
  for(int bx=0;bx<5;bx++)for(int bz=0;bz<5;bz++){
   float cx=-160+bx*80,cz=-160+bz*80;bool park=(bx==1&&bz==1)||(bx==3&&bz==3);bool stadium=bx==4&&bz==0;
   var block=Group("Block "+(bx+1)+"-"+(bz+1)+(park?" Park":stadium?" Sports Ground":bx<2?" Residential":bz<2?" Market":" Downtown"),blockRoot);
   if(park){Floor(Pack+"Natures/Natures_Grass Tile.prefab",block,new Vector3(cx,.08f,cz),58);
    for(int t=0;t<12;t++){float angle=t*Mathf.PI/6;Prop("Natures/Natures_Big Tree",new Vector3(cx+23*Mathf.Cos(angle),.1f,cz+23*Mathf.Sin(angle)),t*37,5);}
    for(int t=0;t<4;t++)Prop("Props/Props_Bench_1",new Vector3(cx-9+t*6,.1f,cz-7),0,3);
   }else if(stadium){Building(Pack+"Buildings/Building_Stadium.prefab",block,new Vector3(cx,.1f,cz),0,48);}
   else for(int a=0;a<2;a++)for(int b=0;b<2;b++){
    float x=cx+(a==0?-16:16),z=cz+(b==0?-16:16);string path;float width=22;
    if(bIndex%4==0){path=custom[(bIndex/4)%custom.Length];width=19;}
    else if(bIndex%4==1&&colorful.Length>0){path=colorful[(bIndex/4)%colorful.Length];width=23;}
    else if(bx<2){path=houses[bIndex%houses.Length];width=24;}
    else if(bz<2){path=shops[bIndex%shops.Length];width=23;}
    else{path=towers[bIndex%towers.Length];width=22;}
    Building(path,block,new Vector3(x,.1f,z),b==0?180:0,width);bIndex++;
   }
   // Trees and lamps sit in the four-metre pavement margin, clear of building lots.
   for(int side=0;side<2;side++)for(int t=0;t<3;t++){
    float x=cx-26+t*26,z=cz+(side==0?-28:28);
    Prop("Props/Props_Street Light",new Vector3(x,.2f,z),side==0?90:270,2.3f);
    if(t!=1)Prop("Natures/Natures_Cube Tree",new Vector3(x+7,.15f,z),0,3.5f);
   }
   Prop("Props/Props_Dustbin",new Vector3(cx+26,.15f,cz-27),0,1);
   if((bx+bz)%2==0){var car="Vehicles/Vehicle with Static Wheels/Vehicle_Car_color0"+(1+(bx+bz)%3);Prop(car,new Vector3(cx-12,.21f,cz-34),90,4.2f);}
  }
  // Edge hooks create reachable chains along the streets across the entire larger map.
  for(int street=0;street<6;street++)for(int step=0;step<21;step++){
   float axis=-200+street*80,p=-200+step*20;Anchor(new Vector3(axis+8,17,p),"North-South Street Hook "+street+"-"+step);Anchor(new Vector3(p,17,axis+8),"East-West Street Hook "+street+"-"+step);
  }
  var gameplay=Group("05 Courier Start and Destination",root);
  var spawn=Group("Courier Spawn and Launch Pad",gameplay);spawn.position=new Vector3(-160,.25f,-194);
  var destination=Group("Delivery Destination and Landing Pad",gameplay);destination.position=new Vector3(160,.25f,194);
  Place(Pack+"Props/Props_Bus Stop.prefab",gameplay,new Vector3(-160,.2f,-188),180,10,true);
  Place(Pack+"Props/Props_BillBoard_small.prefab",gameplay,new Vector3(160,.2f,188),0,5,true);
  var player=GameObject.Find("Courier Player");if(player==null)throw new Exception("Player missing");
  var controller=player.GetComponent("CourierController");Undo.RecordObject(controller,"Reconnect courier city references");var so=new SerializedObject(controller);so.FindProperty("spawn").objectReferenceValue=spawn;var ap=so.FindProperty("swingAnchors");ap.arraySize=anchors.Count;for(int i=0;i<anchors.Count;i++)ap.GetArrayElementAtIndex(i).objectReferenceValue=anchors[i];so.ApplyModifiedProperties();
  Undo.RecordObject(player.transform,"Move courier to new start");player.transform.position=spawn.position+Vector3.up*.94f;
  var cam=Camera.main;Undo.RecordObject(cam,"Expanded city camera");Undo.RecordObject(cam.transform,"Expanded city camera");cam.farClipPlane=1100;cam.transform.position=new Vector3(310,370,-410);cam.transform.LookAt(new Vector3(0,8,0));
  foreach(var old in scene.GetRootGameObjects().Where(g=>g.name=="Kota Kurir").ToArray())Undo.DestroyObjectImmediate(old);
  Undo.RegisterCreatedObjectUndo(root.gameObject,"Expanded KotaKurir city");Undo.CollapseUndoOperations(undo);
  EditorSceneManager.MarkSceneDirty(scene);AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(scene);
  if(SceneView.lastActiveSceneView!=null)SceneView.lastActiveSceneView.LookAt(new Vector3(0,8,0),Quaternion.Euler(52,0,0),300);
  return Newtonsoft.Json.JsonConvert.SerializeObject(new{buildings,roads,props,anchors=anchors.Count,map="420 x 420",packs=new[]{"SimplePoly City","Triangularity/ColorfulCity","Building Asset 2-10"},backup="Assets/Scenes/KotaKurir.BeforeExpansion-20261204.unity"});
 }
}
