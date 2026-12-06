using System;
using System.Linq;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
public static class InspectGameplayAssets {
 public static string Run(){
  var s=SceneManager.GetActiveScene();Directory.CreateDirectory("SceneBackups/BeforeFullGameplay-20261206");EditorSceneManagerBridgeSave();
  var folders=new[]{"Assets/MC","Assets/Floreswa","Assets/PolyOne","Assets/Animation"};
  var models=AssetDatabase.FindAssets("t:GameObject",folders).Select(AssetDatabase.GUIDToAssetPath).Where(p=>p.Contains("/MC/")||p.EndsWith("male01_1.prefab")||p.EndsWith("male02_1.prefab")||p.EndsWith("male03_1.prefab")||p.Contains("/PolyOne/")&&p.EndsWith(".prefab")||p.EndsWith("UAL1_Standard.fbx")).Select(p=>{var g=AssetDatabase.LoadAssetAtPath<GameObject>(p);var rs=g.GetComponentsInChildren<Renderer>(true);var b=rs.Length>0?rs[0].bounds:new Bounds();foreach(var r in rs)b.Encapsulate(r.bounds);var a=g.GetComponentInChildren<Animator>();return new{path=p,bounds=b.ToString(),scale=g.transform.localScale.ToString(),animator=a!=null,avatar=a?.avatar?.name,human=a?.isHuman,clips=AssetDatabase.LoadAllAssetsAtPath(p).OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__preview__")).Select(c=>new{c.name,c.length,human=c.isHumanMotion,loop=c.isLooping}).ToArray(),shaders=rs.SelectMany(r=>r.sharedMaterials).Where(m=>m!=null).Select(m=>m.shader.name).Distinct().ToArray()};}).ToArray();
  var anims=AssetDatabase.FindAssets("t:AnimationClip",new[]{"Assets/Animation","Assets/Floreswa"}).Select(AssetDatabase.GUIDToAssetPath).Distinct().Select(p=>new{path=p,clips=AssetDatabase.LoadAllAssetsAtPath(p).OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__preview__")).Select(c=>c.name).ToArray()}).ToArray();
  File.WriteAllText("Reports/gameplay-asset-inspection.json",Newtonsoft.Json.JsonConvert.SerializeObject(new{models,anims},Newtonsoft.Json.Formatting.Indented));return Newtonsoft.Json.JsonConvert.SerializeObject(new{models,animFiles=anims.Length,npcAnimations=anims.Where(a=>a.path.Contains("Floreswa")),roots=s.GetRootGameObjects().Select(g=>g.name)});
 }
 static void EditorSceneManagerBridgeSave(){var s=SceneManager.GetActiveScene();UnityEditor.SceneManagement.EditorSceneManager.SaveScene(s);string dir="SceneBackups/BeforeFullGameplay-20261206/";if(!File.Exists(dir+"KotaKurir.unity")){File.Copy(s.path,dir+"KotaKurir.unity");File.Copy(s.path+".meta",dir+"KotaKurir.unity.meta");foreach(var f in Directory.GetFiles("Assets/Scripts","*.cs"))File.Copy(f,dir+Path.GetFileName(f));}}
}
