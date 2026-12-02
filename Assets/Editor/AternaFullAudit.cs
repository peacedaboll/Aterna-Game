using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Aterna.Arama;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

[InitializeOnLoad]
public static class AternaFullAudit
{
    static AternaFullAudit(){EditorApplication.update+=Tick;}
    static void Tick()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||!File.Exists("Temp/Briar/audit.request"))return;
        File.Delete("Temp/Briar/audit.request");var lines=new List<string>();
        try
        {
            foreach(var entry in EditorBuildSettings.scenes.Where(s=>s.enabled))
            {
                var scene=EditorSceneManager.OpenScene(entry.path);var roots=scene.GetRootGameObjects();var all=roots.SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();
                var components=all.SelectMany(t=>t.GetComponents<MonoBehaviour>()).ToArray();
                Check(components.All(c=>c),scene.name+": no missing scripts",lines);
                foreach(var text in components.OfType<LocalizedText>())Check(AternaLocalization.Get(text.Key)!=text.Key,scene.name+": localization key "+text.Key,lines);
                foreach(var button in all.Select(t=>t.GetComponent<Button>()).Where(b=>b))
                    for(int i=0;i<button.onClick.GetPersistentEventCount();i++)Check(button.onClick.GetPersistentTarget(i)&&!string.IsNullOrEmpty(button.onClick.GetPersistentMethodName(i)),scene.name+": callback "+button.name+" #"+i,lines);
                if(scene.name=="Arama")
                {
                    var boss=components.OfType<AramaBoss>().Single();Check(boss.GetComponent<Health>().MaxHealth==350&&components.OfType<AramaEndUI>().Single().boss==boss, "Arama: boss HP and HUD references",lines);
                    Check(components.OfType<AramaEnemy>().All(e=>e.GetComponents<AramaDamageReaction>().Length==1),"Arama: one reaction per enemy",lines);
                    Check(components.OfType<AramaExit>().Single().ui&&components.OfType<AramaExit>().Single().hint,"Arama: exit references",lines);
                    Check(components.OfType<BriarHUD>().Count()==1,"Arama: one charge HUD",lines);
                    var pickup=components.OfType<AramaPersistentPickup>().Single(p=>p.itemId==AramaProgress.HunterCache);
                    Check(pickup.GetComponentInChildren<BriarVisual>(true)&&pickup.GetComponentsInChildren<SpriteRenderer>(true).All(r=>!r.enabled),"Arama: old gun image hidden; living relic installed",lines);
                }
                if(scene.name=="Traning")Check(!components.OfType<BriarHUD>().Any(),"Traning: no unavailable-weapon HUD",lines);
                lines.Add("INFO "+scene.name+": "+all.Length+" objects, "+components.Length+" scripts, "+all.Count(t=>t.GetComponent<Button>())+" buttons");
            }
        }
        catch(Exception e){lines.Add("FAIL "+e);}
        finally{Directory.CreateDirectory("docs/art/full-review");File.WriteAllLines("docs/art/full-review/edit-mode.txt",lines);EditorSceneManager.OpenScene("Assets/Scenes/Arama.unity");}
    }
    static void Check(bool ok,string label,List<string> lines){lines.Add((ok?"PASS ":"FAIL ")+label);}
}
