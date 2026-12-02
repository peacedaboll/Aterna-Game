#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using Aterna.Arama;

public sealed class AramaConclusionChecks : MonoBehaviour
{
    readonly List<string> results = new List<string>();
    string Dir => Path.GetFullPath("docs/arama-conclusion-2026-11-25/" + (Application.isEditor ? "editor" : "windows")) + "/";
    string save; bool existed, restored; GameLanguage language;
    GameObject player; Rigidbody2D body; Health hp; AramaBoss boss; AramaEndUI ui;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap() { if (Environment.GetCommandLineArgs().Contains("-aramaConclusionQA")) new GameObject("Arama conclusion verification").AddComponent<AramaConclusionChecks>(); }
    void Check(bool ok, string message) { results.Add((ok ? "PASS " : "FAIL ") + message); File.WriteAllLines(Dir + "progress.txt", results); if (!ok) throw new Exception(message); }
    void Bind() { player = GameObject.FindGameObjectWithTag("Player"); player.GetComponent<PlayerController>().enabled = false; body = player.GetComponent<Rigidbody2D>(); hp = player.GetComponent<Health>(); hp.CanTakeDamage = false; boss = FindObjectOfType<AramaBoss>(); ui = FindObjectOfType<AramaEndUI>(); }
    void Move(float x) { body.velocity = Vector2.zero; body.position = new Vector2(x, -3.07f); player.transform.position = body.position; Physics2D.SyncTransforms(); }
    void Restore() { if (restored) return; restored = true; if (existed) PlayerPrefs.SetString(AramaProgress.SaveKey, save); else PlayerPrefs.DeleteKey(AramaProgress.SaveKey); PlayerPrefs.Save(); AramaProgress.Reload(); GameSettings.PreviewLanguage(language); Time.timeScale = 1; }
    void OnDestroy() { Restore(); }
    void OnApplicationQuit() { Restore(); }
    IEnumerator Start()
    {
        DontDestroyOnLoad(gameObject); Application.runInBackground = true; Directory.CreateDirectory(Dir);
        existed = PlayerPrefs.HasKey(AramaProgress.SaveKey); save = PlayerPrefs.GetString(AramaProgress.SaveKey); language = GameSettings.RuntimeLanguage;
        PlayerPrefs.DeleteKey(AramaProgress.SaveKey); AramaProgress.Reload();
        var stack = new Stack<IEnumerator>(); stack.Push(Run());
        while (stack.Count > 0)
        {
            object value;
            try { if (!stack.Peek().MoveNext()) { stack.Pop(); continue; } value = stack.Peek().Current; }
            catch (Exception e) { results.Add("FAIL " + e); break; }
            if (value is IEnumerator nested && !(value is CustomYieldInstruction)) { stack.Push(nested); continue; }
            yield return value;
        }
        Restore(); File.WriteAllLines(Dir + "results.txt", results);
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit(results.Any(r => r.StartsWith("FAIL")) ? 1 : 0);
#endif
    }
    IEnumerator Shot(string name) { yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot(Dir + name + ".png"); yield return new WaitForEndOfFrame(); }
    static void Size(int w, int h)
    {
#if UNITY_EDITOR
        Type.GetType("AternaUIReview, Assembly-CSharp-Editor").GetMethod("SetSize", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { w, h });
#else
        Screen.SetResolution(w, h, false);
#endif
    }
    IEnumerator Run()
    {
        SceneManager.LoadScene("Arama"); yield return new WaitForSeconds(.7f); Bind();
        Check(!AramaProgress.Completed && AramaJourney.SecretsFound == 0, "Fresh chapter has no completion or discoveries");
        Move(249); yield return new WaitForSeconds(.2f); FindObjectOfType<AramaExit>().Complete();
        Check(!ui.IsOpen && !AramaProgress.Completed, "Eastern exit cannot bypass the living boss");
        AramaProgress.Collect(AramaProgress.Hook); Move(175); yield return new WaitForSeconds(.3f);
        yield return Shot("arena-approach");
        Move(191); yield return new WaitForSeconds(.2f);
        Check(boss.IsEngaged && ui.bossBar.activeSelf, "Entering the arena starts the encounter and boss HUD");
        yield return Shot("phase-awakening");
        boss.GetComponent<Health>().TakeDamage(180); yield return null;
        Check(boss.IsEnraged && ui.bossBar.GetComponentsInChildren<TMP_Text>().Any(t => t.text.Contains("Ярость") || t.text.Contains("Enraged")), "Half health changes the named encounter phase");
        yield return Shot("phase-enraged");
        boss.GetComponent<Health>().TakeDamage(90); yield return null;
        Check(boss.IsDesperate, "Quarter health enters the last stand");
        yield return Shot("phase-last-stand");
        boss.GetComponent<Health>().TakeDamage(1000); yield return new WaitForSeconds(.15f);
        Check(AramaProgress.BossDefeated && !boss.DeathAnimationFinished && !AramaProgress.RootStepSeen, "Victory is saved immediately but the reward announcement waits for death animation");
        yield return Shot("death-unobstructed");
        yield return new WaitForSeconds(boss.deathSeconds + .1f);
        Check(boss.DeathAnimationFinished && AramaProgress.RootStepSeen && !ui.IsOpen && Time.timeScale == 1, "Death completes into Rootstep handover without freezing exploration");
        yield return Shot("rootstep-handover");
        var gate = FindObjectOfType<AramaBossGate>();
        Check(gate.GetComponentsInChildren<Collider2D>().All(c => !c.enabled), "Victory opens the eastern route");
        Move(219); yield return new WaitForSeconds(.3f);
        var passage = FindObjectsOfType<RootPassage>().First(p => p.entersDepths);
        Move(passage.transform.position.x); yield return new WaitForSeconds(.2f);
        Check(player.GetComponent<AramaRootStep>().TryStep(passage), "Earned ability actually traverses the optional Rootwell seal");
        Check(player.GetComponent<AramaDepths>().IsInside, "Post-boss exploration enters the underground branch");
        SceneManager.LoadScene("Arama"); yield return new WaitForSeconds(.7f); Bind();
        Check(boss.IsDefeated && boss.DeathAnimationFinished && AramaProgress.RootStepSeen && !AramaProgress.Completed, "Saved boss victory resumes exploration without replaying the handover");
        var map = player.GetComponent<RootwaysMap>(); Check(map.Open(), "Post-boss map opens with the new exploration direction");
        yield return new WaitForEndOfFrame();
        Check(GameObject.Find("Western return connection") && GameObject.Find("Rootwell descent connection"), "Map draws both links between the surface and underground loop");
        foreach(var t in GameObject.Find("Area map panel").GetComponentsInChildren<TMP_Text>()){t.ForceMeshUpdate();Check(!t.isTextOverflowing,"Map text fits after adding chapter direction: "+t.text.Split('\n')[0]);}
        yield return Shot("post-boss-map"); map.Close();
        Move(249); yield return new WaitForSeconds(.3f); FindObjectOfType<AramaExit>().Complete(); yield return null;
        Check(ui.IsOpen && AramaProgress.Completed && Time.timeScale == 0, "Reaching the exit completes and saves the chapter");
        Check(EventSystem.current && EventSystem.current.currentSelectedGameObject == ui.primaryLabel.GetComponentInParent<Button>().gameObject, "Epilogue initially selects the map button for keyboard navigation");
        foreach (var lang in new[] { GameLanguage.Russian, GameLanguage.English })
        foreach (var size in new[] { new Vector2Int(1920,1080), new Vector2Int(1280,960) })
        {
            GameSettings.PreviewLanguage(lang); Size(size.x,size.y); yield return new WaitForSecondsRealtime(.4f);
            Canvas.ForceUpdateCanvases();
            var buttons = ui.panel.GetComponentsInChildren<Button>();
            Check(buttons.Length == 3, "Epilogue offers map, exploration and menu at " + lang + size);
            foreach (var text in ui.panel.GetComponentsInChildren<TMP_Text>()) { text.ForceMeshUpdate(); Check(!text.isTextOverflowing, "Epilogue text fits: " + text.name + " " + lang + size); }
            yield return Shot("epilogue-" + lang + "-" + size.x + "x" + size.y);
        }
        var before = body.position; var explore=ui.panel.GetComponentsInChildren<Button>().First(b=>b.name=="ContinueExploringButton");EventSystem.current.SetSelectedGameObject(explore.gameObject);ExecuteEvents.Execute(explore.gameObject,new BaseEventData(EventSystem.current),ExecuteEvents.submitHandler);yield return null;
        Check(!ui.IsOpen && Time.timeScale == 1 && AramaProgress.Completed && Vector2.Distance(body.position,before)<.2f, "Keep exploring resumes in place and preserves completed status");
        AramaProgress.Collect(RootReward.MossHeart); AramaProgress.Collect(AramaProgress.Seal);
        Check(AramaJourney.SecretsFound == 2, "Epilogue discovery count reflects optional rewards rather than mandatory abilities");
        FindObjectOfType<AramaExit>().Complete(); yield return null;
        Check(ui.IsOpen && ui.description.GetComponent<TMP_Text>().text.Contains("2 / 4"), "Exit can be revisited with an updated exploration recap");
        ui.Primary(); yield return new WaitForSecondsRealtime(.8f);
        Check(SceneManager.GetActiveScene().name == "Map" && Time.timeScale == 1 && AramaProgress.Completed, "Finished chapter returns to world map with progress intact");
    }
}
#endif
