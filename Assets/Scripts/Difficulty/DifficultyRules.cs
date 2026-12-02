using UnityEngine;
using UnityEngine.SceneManagement;

public enum GameDifficulty { Easy, Normal, Trial }

public static class DifficultyRules
{
    // Training teaches controls without exposing campaign aggression or lethal traps.
    public static GameDifficulty? VerificationOverride;
    static GameDifficulty chapterDifficulty;
    public static void EnterChapter(){chapterDifficulty=GameSettings.RuntimeDifficulty;}
    public static GameDifficulty Selected => VerificationOverride??(IsCampaign?chapterDifficulty:GameSettings.RuntimeDifficulty);
    public static GameDifficulty Combat => SceneManager.GetActiveScene().name=="Traning"?GameDifficulty.Easy:Selected;
    public static bool IsCampaign { get {string s=SceneManager.GetActiveScene().name;return s=="Arama"||s=="Batava"||s=="CTown"||s=="ZeroHour";} }
    public static int RestLimit => Selected==GameDifficulty.Easy?99:Selected==GameDifficulty.Normal?4:2;
    public static float PlayerHealth(bool vesper)=>vesper?(Selected==GameDifficulty.Easy?100:Selected==GameDifficulty.Normal?50:25):(Selected==GameDifficulty.Trial?5:10);
    public static bool Knockback(GameObject player)=>Combat!=GameDifficulty.Easy||player.GetComponent<VesperPlayer>();
    public static float Tempo => Combat==GameDifficulty.Easy?1.2f:Combat==GameDifficulty.Normal?1:.83f;
    public static float Incoming(float amount,Health target)
    {
        bool vesper=target.GetComponent<VesperPlayer>();
        float value=Combat==GameDifficulty.Easy?amount:Combat==GameDifficulty.Normal?Mathf.Ceil(Mathf.Max(amount*1.25f,vesper?target.MaxHealth*.06f:0)):Mathf.Ceil(Mathf.Max(amount*1.5f,vesper?target.MaxHealth*.12f:0));
        // Ordinary attacks cannot kill a fully healthy player in a single hit. Hazards use a separate route.
        return Mathf.Min(value,Mathf.Max(1,target.MaxHealth-1));
    }
    public static bool Hazard(Health player)
    {
        if(!player||player.IsDead||!player.CanTakeDamage)return false;
        if(Combat==GameDifficulty.Easy)return player.TryTakeDamage(1);
        return player.KillByHazard();
    }
}
