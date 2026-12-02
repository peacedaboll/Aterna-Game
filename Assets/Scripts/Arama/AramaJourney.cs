namespace Aterna.Arama
{
    /// <summary>Chapter direction and optional discoveries, shared by map and epilogue.</summary>
    public static class AramaJourney
    {
        public static int SecretsFound =>
            (AramaProgress.SecretFound(AramaProgress.HunterCache) ? 1 : 0) +
            (AramaProgress.SecretFound(AramaProgress.Seal) ? 1 : 0) +
            (AramaProgress.SecretFound(RootReward.MossHeart) ? 1 : 0) +
            (AramaProgress.SecretFound(RootReward.SeedCore) ? 1 : 0)+
            (AramaProgress.SecretFound(AramaDawnMemory.Item) ? 1 : 0);

        public static string Direction => !AramaProgress.Has(AramaProgress.Hook)
            ? RootwaysText.Pick("Найти крюк", "Find the grapple")
            : !AramaProgress.BossDefeated
            ? RootwaysText.Pick("Победить Регента", "Defeat the Regent")
            : !AramaProgress.FinalBossDefeated? AramaProgress.CleansedNodes<3
            ? RootwaysText.Pick("Очистить узлы: ","Cleanse the roots: ")+AramaProgress.CleansedNodes+" / 3"
            : RootwaysText.Pick("Победить Матерь корней","Defeat the Mother of Roots")
            : RootwaysText.Pick("Лес освобождён","The forest is free");

        public static string Epilogue => RootwaysText.Pick(
            "Матерь корней повержена. Лес свободен.\nНайдено реликвий: " + SecretsFound + " / 5",
            "The Mother of Roots has fallen. The forest is free.\nRelics found: " + SecretsFound + " / 5");
    }
}


