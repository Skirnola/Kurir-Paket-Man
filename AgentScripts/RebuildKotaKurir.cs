using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
public static class RebuildKotaKurir {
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
  if(new[]{1,2,9,10}.Any(i=>path=="Assets/Building Asset/Building "+i+".fbx"))throw new Exception("Excluded asset");
  var asset=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(asset==null)throw new Exception("Missing asset "+path);
  var g=(GameObject)PrefabUtility.InstantiatePrefab(asset);g.transform.SetParent(parent,false);g.transform.localPosition=Vector3.zero;g.transform.localRotation=Quaternion.Euler(0,yaw,0)*asset.transform.localRotation;
  var b=BoundsOf(g);if(footprint>0){float factor=footprint/Mathf.Max(b.size.x,b.size.z);g.transform.localScale*=factor;b=BoundsOf(g);}
  g.transform.position+=new Vector3(pos.x-b.center.x,pos.y-b.min.y,pos.z-b.center.z);
  foreach(var r in g.GetComponentsInChildren<Renderer>(true)){r.sharedMaterials=r.sharedMaterials.Select(Compatible).ToArray();r.gameObject.isStatic=true;}
  if(collision){foreach(var f in g.GetComponentsInChildren<MeshFilter>(true)){if(f.sharedMesh!=null&&f.GetComponent<Collider>()==null){var c=f.gameObject.AddComponent<MeshCollider>();c.sharedMesh=f.sharedMesh;}}}
  return g;
 }
 static void Floor(string path,Transform parent,Vector3 pos,float size){var g=Place(path,parent,pos,0,size);var b=BoundsOf(g);var c=g.AddComponent<BoxCollider>();c.center=g.transform.InverseTransformPoint(new Vector3(b.center.x,b.max.y-.15f,b.center.z));c.size=new Vector3(b.size.x/Mathf.Abs(g.transform.lossyScale.x),.3f/Mathf.Abs(g.transform.lossyScale.y),b.size.z/Mathf.Abs(g.transform.lossyScale.z));}
 static void Prop(string name,Vector3 pos,float yaw=0,float width=0){Place(Pack+name+".prefab",propRoot,pos,yaw,width,true);props++;}
 static void Anchor(Vector3 pos,string name){var a=Group(name,anchorRoot);a.position=pos;anchors.Add(a);}
 static GameObject Building(string path,Transform parent,Vector3 pos,float yaw,float footprint){var g=Place(path,parent,pos,yaw,footprint,true);buildings++;var b=BoundsOf(g);float y=b.max.y+1.2f;Anchor(new Vector3(b.min.x-.8f,y,b.center.z),g.name+" West Hook");Anchor(new Vector3(b.max.x+.8f,y,b.center.z),g.name+" East Hook");return g;}
 static string Family(string path){return System.Text.RegularExpressions.Regex.Replace(System.IO.Path.GetFileNameWithoutExtension(path),"_color[0-9]+","");}
 class Lot { public string path;public Vector3 pos;public float yaw,width;public int bx,bz; }
 static float Distance(Vector3 a,Vector3 b){return Vector2.Distance(new Vector2(a.x,a.z),new Vector2(b.x,b.z));}
 static bool IsPark(int x,int z){return (x==1&&z==1)||(x==1&&z==5)||(x==5&&z==1)||(x==5&&z==5)||(x==3&&z==3);}
 static List<Lot> Plan(){
  var simple=AssetDatabase.FindAssets("t:Prefab",new[]{Pack+"Buildings"}).Select(AssetDatabase.GUIDToAssetPath).Where(p=>!p.Contains("Stadium")).ToArray();
  var colorful=AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/Triangularity/ColorfulCity/Prefabs"}).Select(AssetDatabase.GUIDToAssetPath).Where(p=>Path.GetFileName(p).StartsWith("Building")).ToArray();
  var catalog=simple.Concat(colorful).Concat(Enumerable.Range(3,6).Select(i=>"Assets/Building Asset/Building "+i+".fbx")).OrderBy(p=>p).ToArray();
  var rng=new System.Random(41026);var lots=new List<Lot>();
  for(int x=0;x<7;x++)for(int z=0;z<7;z++){if(IsPark(x,z)||(x==6&&z==0))continue;for(int a=0;a<2;a++)for(int b=0;b<2;b++)lots.Add(new Lot{pos=new Vector3(-300+x*100+(a==0?-21:21),.1f,-300+z*100+(b==0?-21:21)),yaw=b==0?180:0,bx=x,bz=z});}
  lots=lots.OrderBy(l=>rng.Next()).ToList();var assigned=new List<Lot>();
  foreach(var lot in lots){
   string best=null;double bestScore=double.MinValue;
   foreach(var path in catalog){var same=assigned.Where(l=>Family(l.path)==Family(path)).ToArray();float near=same.Length==0?1000:same.Min(l=>Distance(l.pos,lot.pos));if(near<180)continue;
    bool home=path.Contains("House"),tower=path.Contains("Sky_")||path.Contains("Building Asset")||path.Contains("Tall");
    double score=Math.Min(near,450)-same.Length*125+rng.NextDouble()*20+(lot.bx<2&&home?60:0)+(lot.bx>3&&tower?60:0);
    if(score>bestScore){best=path;bestScore=score;}
   }
   if(best==null)throw new Exception("Cannot satisfy building separation at "+lot.pos);
   lot.path=best;lot.width=best.Contains("House")?22+(float)rng.NextDouble()*5:25+(float)rng.NextDouble()*8;assigned.Add(lot);
  }return lots;
 }
 static void Detail(string path,Vector3 pos,float yaw=0,float width=0){Place(path,propRoot,pos,yaw,width,true);props++;}
 public static string Run(){
  var scene=SceneManager.GetActiveScene();if(scene.name!="KotaKurir"||EditorApplication.isPlaying)throw new Exception("KotaKurir Edit Mode required");
  if(!File.Exists("Assets/Scenes/KotaKurir.BeforeSecondExpansion-20261204.unity"))throw new Exception("Backup missing");
  var old=GameObject.Find("Kota Kurir Expanded City");if(old==null)throw new Exception("Original city missing");
  var plan=Plan();float minRepeat=10000;for(int i=0;i<plan.Count;i++)for(int j=i+1;j<plan.Count;j++)if(Family(plan[i].path)==Family(plan[j].path))minRepeat=Mathf.Min(minRepeat,Distance(plan[i].pos,plan[j].pos));
  Undo.IncrementCurrentGroup();int undo=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("Larger varied KotaKurir city");
  root=Group("Kota Kurir Metropolitan City",null);roadRoot=Group("01 Connected Streets",root);blockRoot=Group("02 Neighborhoods and Parks",root);propRoot=Group("03 Decorations and Street Life",root);anchorRoot=Group("04 Swing Network",root);
  try{
   for(int ix=0;ix<36;ix++)for(int iz=0;iz<36;iz++){
    float x=-350+ix*20,z=-350+iz*20;bool rx=ix%5==0,rz=iz%5==0;
    string name="Road Concrete Tile Small";float yaw=0;
    if(rx||rz){roads++;if(rx&&rz){name="Road Intersection_01";if((ix==0||ix==35)&&(iz==0||iz==35)){name="Road Corner_01";yaw=ix==0?(iz==0?0:90):(iz==0?270:180);}else if(ix==0||ix==35||iz==0||iz==35){name="Road T_Intersection_01";yaw=ix==0?90:ix==35?270:iz==0?0:180;}}else{name="Road Lane_01";yaw=rx?0:90;}}
    Floor(Pack+"Roads/"+name+".prefab",roadRoot,new Vector3(x,rx||rz?0:.04f,z),20);roadRoot.GetChild(roadRoot.childCount-1).Rotate(0,yaw,0,Space.World);
   }
   var blocks=new Dictionary<string,Transform>();
   var treePaths=AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/Triangularity/ColorfulCity/Prefabs"}).Select(AssetDatabase.GUIDToAssetPath).Where(p=>Path.GetFileName(p).StartsWith("Tree")).OrderBy(p=>p).ToArray();
   for(int bx=0;bx<7;bx++)for(int bz=0;bz<7;bz++){
    float cx=-300+bx*100,cz=-300+bz*100;bool park=IsPark(bx,bz);var block=Group("District "+(bx+1)+"-"+(bz+1)+(park?" Garden Park":bx<2?" Residential":bx>3?" Skyline":" Shops and Civic"),blockRoot);blocks[bx+","+bz]=block;
    if(park){Floor(Pack+"Natures/Natures_Grass Tile.prefab",block,new Vector3(cx,.08f,cz),78);
     for(int t=-3;t<=3;t++){Floor(Pack+"Roads/Road Concrete Tile Small.prefab",block,new Vector3(cx+t*10,.13f,cz),10);if(t!=0)Floor(Pack+"Roads/Road Concrete Tile Small.prefab",block,new Vector3(cx,.13f,cz+t*10),10);}
     for(int k=0;k<16;k++){float angle=k*Mathf.PI/8;Detail(treePaths[(k+bx*3+bz)%treePaths.Length],new Vector3(cx+31*Mathf.Cos(angle),.12f,cz+31*Mathf.Sin(angle)),k*23,5+(k%3));}
     for(int k=0;k<4;k++){float sx=k%2==0?-1:1,sz=k<2?-1:1;Prop("Props/Props_Bench_2",new Vector3(cx+sx*9,.16f,cz+sz*13),sx>0?90:270,4);Prop("Natures/Natures_Bush_0"+(1+k%3),new Vector3(cx+sx*20,.12f,cz+sz*21),k*90,5);Prop("Natures/Natures_Rock_small",new Vector3(cx+sx*24,.12f,cz+sz*14),k*70,3);}
     if(bx==1&&bz==5)Prop("Props/Props_Windmill",new Vector3(cx+19,.12f,cz+20),20,10);
    }
    if(bx==6&&bz==0)Building(Pack+"Buildings/Building_Stadium.prefab",block,new Vector3(cx,.1f,cz),0,68);
    for(int side=0;side<2;side++){
     float s=side==0?-1:1;
     Prop("Props/Props_Bench_1",new Vector3(cx,.15f,cz+s*37),side*180,4);
     Prop("Natures/Natures_Pot Bush_big",new Vector3(cx-5,.15f,cz+s*37),0,2);
     Prop("Props/Props_Dustbin",new Vector3(cx+5,.15f,cz+s*37),0,1.2f);
     Prop("Props/Props_Hydrant",new Vector3(cx+s*38,.15f,cz+4),0,1);
     Detail(treePaths[(bx*7+bz+side*5)%treePaths.Length],new Vector3(cx+s*37,.15f,cz),0,4.5f);
     Prop("Props/Props_Traffic Sign_"+((bx+bz)%2==0?"stop":"speed limit"),new Vector3(cx+s*43,.21f,cz+s*41),side*180,1.5f);
    }
    if((bx+bz)%3==0)Prop("Props/Props_Bus Stop",new Vector3(cx-14,.2f,cz-37),180,8);
    if((bx*3+bz)%4==0){Prop("Props/Props_BillBoard_medium",new Vector3(cx+37,.15f,cz-12),90,6);}
    var vehicleNames=new[]{"Vehicle_Car_color01","Vehicle_Taxi","Vehicle_SUV_color02","Vehicle_Pick up Truck_color03","Vehicle_Police Car","Vehicle_Truck_color01","Vehicle_Bus_color02"};
    for(int v=0;v<2;v++)Prop("Vehicles/Vehicle with Static Wheels/"+vehicleNames[(bx*3+bz+v)%vehicleNames.Length],new Vector3(cx-18+v*36,.21f,cz+(v==0?-46:46)),v==0?90:270,v==0?4.5f:5.5f);
    if(bx==4&&bz==1){for(int k=0;k<5;k++)Prop("Props/Props_Traffic cone",new Vector3(cx-10+k*3,.21f,cz-44),0,.7f);Prop("Props/Props_Traffic Control Barrier Fence",new Vector3(cx-17,.21f,cz-44),90,4);}
   }
   int index=0;
   foreach(var lot in plan){var g=Building(lot.path,blocks[lot.bx+","+lot.bz],lot.pos,lot.yaw,lot.width);var b=BoundsOf(g);
    // Give the taller district selected landmarks a stronger skyline, keeping footprint inside each lot.
    if(lot.bx>=3&&index%3==0&&!lot.path.EndsWith(".fbx")){float heightFactor=1.2f+(index%4)*.12f;g.transform.localScale=new Vector3(g.transform.localScale.x,g.transform.localScale.y*heightFactor,g.transform.localScale.z);var nb=BoundsOf(g);g.transform.position+=Vector3.up*(.1f-nb.min.y);b=BoundsOf(g);anchors[anchors.Count-2].position=new Vector3(b.min.x-.8f,b.max.y+1.2f,b.center.z);anchors[anchors.Count-1].position=new Vector3(b.max.x+.8f,b.max.y+1.2f,b.center.z);}
    if(lot.path.Contains("Sky_")||lot.path.Contains("Residential")||lot.path.Contains("Super Market")||lot.path.Contains("Factory")){
     Prop("Props/Props_Roof prop air",new Vector3(b.center.x-b.size.x*.18f,b.max.y+.04f,b.center.z),lot.yaw,3);
     Prop("Props/Props_Roof Solar Panel",new Vector3(b.center.x+b.size.x*.18f,b.max.y+.04f,b.center.z),lot.yaw,4);
     if(index%2==0)Prop("Props/Props_Roof Antenna",new Vector3(b.center.x,b.max.y+.04f,b.center.z+b.size.z*.2f),0,2);
    }
    if(lot.path.Contains("Coffee Shop")){Prop("Props/Props_Coffee shop chair",new Vector3(lot.pos.x,.15f,lot.pos.z+(lot.yaw==0?1:-1)*18),lot.yaw,2);}
    index++;
   }
   // Supported, reachable street hooks spaced every twenty units.
   var lamps=Group("05 Boulevard Swing Lamps",root);
   for(int street=0;street<8;street++)for(int step=0;step<36;step++)for(int axis=0;axis<2;axis++){
    float line=-350+street*100,p=-350+step*20;var pos=axis==0?new Vector3(line+8,.2f,p):new Vector3(p,.2f,line+8);
    // One support at coincident junctions is enough.
    if(axis==1&&step%5==0)continue;
    var lamp=Place(Pack+"Props/Props_Street Light.prefab",lamps,pos,axis==0?180:90,6.3f,true);var b=BoundsOf(lamp);Anchor(new Vector3(b.center.x,b.max.y+.8f,b.center.z),"Street Hook "+street+"-"+step+"-"+axis);
   }
   var gameplay=Group("06 Courier Start and Destination",root);var spawn=Group("Courier Spawn and Launch Pad",gameplay);spawn.position=new Vector3(-300,.25f,-344);var end=Group("Delivery Destination and Landing Pad",gameplay);end.position=new Vector3(300,.25f,344);
   var player=GameObject.Find("Courier Player");var controller=player.GetComponent("CourierController");Undo.RecordObject(controller,"Reconnect expanded city");var so=new SerializedObject(controller);so.FindProperty("spawn").objectReferenceValue=spawn;var ap=so.FindProperty("swingAnchors");ap.arraySize=anchors.Count;for(int i=0;i<anchors.Count;i++)ap.GetArrayElementAtIndex(i).objectReferenceValue=anchors[i];so.ApplyModifiedProperties();Undo.RecordObject(player.transform,"Move courier start");player.transform.position=spawn.position+Vector3.up*.94f;
   var cam=Camera.main;Undo.RecordObject(cam,"Larger map camera");Undo.RecordObject(cam.transform,"Larger map camera");cam.farClipPlane=2000;cam.transform.position=new Vector3(550,660,-750);cam.transform.LookAt(new Vector3(0,12,0));
   Undo.DestroyObjectImmediate(old);Undo.RegisterCreatedObjectUndo(root.gameObject,"Metropolitan city");Undo.CollapseUndoOperations(undo);
   AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);if(SceneView.lastActiveSceneView!=null)SceneView.lastActiveSceneView.LookAt(new Vector3(0,15,0),Quaternion.Euler(53,0,0),520);
   File.WriteAllText("AgentScripts/CityLayout.json",Newtonsoft.Json.JsonConvert.SerializeObject(plan.Select(l=>new{asset=l.path,family=Family(l.path),x=l.pos.x,z=l.pos.z,width=l.width}),Newtonsoft.Json.Formatting.Indented));
   return Newtonsoft.Json.JsonConvert.SerializeObject(new{map="720 x 720",buildings,roadTiles=roads,decorations=props,supportedStreetHooks=lamps.childCount,anchors=anchors.Count,minimumRepeatedModelDistance=minRepeat,uniqueBuildingModels=plan.Select(l=>Family(l.path)).Distinct().Count()});
  }catch{if(root!=null)UnityEngine.Object.DestroyImmediate(root.gameObject);throw;}
 }
}

