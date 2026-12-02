using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace Aterna.Arama
{
    public sealed class AramaEndUI : MonoBehaviour
    {
        public AramaBoss boss;
        public AramaFinalBoss finalBoss;
        public GameObject bossBar, panel;
        public Slider healthBar;
        public TMP_Text healthValue;
        public LocalizedText title, description, primaryLabel, secondaryLabel;
        private bool complete;
        private int openedFrame;
        private Button exploreButton;
        private TMP_Text bossName;
        private PlayerController player;
        private bool approachShown;
        private BossHealthView sharedHealth;
        public bool IsOpen => panel && panel.activeSelf;
        private void Start()
        {
            player = FindObjectOfType<PlayerController>();
            sharedHealth=gameObject.AddComponent<BossHealthView>();
            if (bossBar) { var name = bossBar.transform.Find("Name"); if (name) bossName = name.GetComponent<TMP_Text>(); }
            // Reuse the authored button style and navigation; retain all existing destinations.
            if (primaryLabel && secondaryLabel)
            {
                var primary = primaryLabel.GetComponentInParent<Button>(true);
                var secondary = secondaryLabel.GetComponentInParent<Button>(true);
                if (primary && secondary)
                {
                    exploreButton = Instantiate(secondary, secondary.transform.parent);
                    exploreButton.name = "ContinueExploringButton";
                    exploreButton.onClick = new Button.ButtonClickedEvent();
                    exploreButton.onClick.AddListener(ContinueExploring);
                    foreach (var localized in exploreButton.GetComponentsInChildren<LocalizedText>(true)) localized.enabled = false;
                    primary.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -95);
                    exploreButton.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -180);
                    secondary.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -265);
                }
            }
        }
        private void Update()
        {
            if (IsOpen && Time.frameCount > openedFrame && Input.GetKeyDown(KeyCode.E))
            {
                Primary();
                return;
            }
            bool finalFight=finalBoss&&finalBoss.IsEngaged&&!finalBoss.IsDefeated;
            if (bossBar) bossBar.SetActive(false);
            bool regentFight=boss&&boss.IsEngaged&&!boss.IsDefeated;
            if(sharedHealth)sharedHealth.Present(finalFight?finalBoss.GetComponent<Health>():boss?boss.GetComponent<Health>():null,
                finalFight?RootwaysText.Pick("МАТЕРЬ КОРНЕЙ","MOTHER OF ROOTS"):RootwaysText.Pick("ПОЛЫЙ РЕГЕНТ","HOLLOW REGENT"),
                finalFight?RootwaysText.Pick("Фаза ","Phase ")+finalBoss.Phase:boss&&boss.IsDesperate?RootwaysText.Pick("Последний натиск","Last stand"):boss&&boss.IsEnraged?RootwaysText.Pick("Ярость","Enraged"):"",finalFight||regentFight);
            if ((finalFight||boss) && healthBar)
            {
                var health = finalFight?finalBoss.GetComponent<Health>():boss.GetComponent<Health>();
                healthBar.maxValue = health.MaxHealth; healthBar.value = health.CurrentHealth;
                if (healthValue) healthValue.text = Mathf.CeilToInt(health.CurrentHealth) + " / " + Mathf.CeilToInt(health.MaxHealth);
            }
            if (bossName && finalFight)bossName.text=RootwaysText.Pick("МАТЕРЬ КОРНЕЙ", "MOTHER OF ROOTS")+" · "+RootwaysText.Pick("Фаза ","Phase ")+finalBoss.Phase;
            else if (bossName && boss && boss.IsEngaged)
                bossName.text = RootwaysText.Pick("ПОЛЫЙ РЕГЕНТ", "HOLLOW REGENT") + " · " +
                    (boss.IsDesperate ? RootwaysText.Pick("Последний натиск", "Last stand") :
                    boss.IsEnraged ? RootwaysText.Pick("Ярость", "Enraged") : RootwaysText.Pick("Пробуждение", "Awakening"));
            if (!approachShown && boss && !AramaProgress.BossDefeated && player &&
                player.transform.position.x > boss.arenaLeft - 7 && player.transform.position.x < boss.arenaLeft &&
                Time.timeScale > 0 && !player.GetComponent<Health>().IsDead)
            {
                approachShown = true;
                var hud = FindObjectOfType<PlayerHUD>();
                if (hud) hud.ShowNotification(RootwaysText.Pick(
                    "",
                    ""));
            }
            if (IsOpen && complete)
            {
                description.GetComponent<TMP_Text>().text = AramaJourney.Epilogue;
                if (exploreButton) exploreButton.GetComponentInChildren<TMP_Text>().text = RootwaysText.Pick("Продолжить исследование", "Keep exploring");
            }
        }
        public void ShowCompletion()
        {
            if(!AramaProgress.FinalBossDefeated)return;
            Aterna.Audio.AternaAudio.Play(Aterna.Audio.SoundCue.Victory); complete = true;
            title.SetKey("arama.level_victory"); description.SetKey("arama.level_victory_body");
            primaryLabel.SetKey("arama.map"); secondaryLabel.SetKey("pause.main");
            openedFrame = Time.frameCount; panel.SetActive(true); Time.timeScale = 0;
            if (EventSystem.current && primaryLabel)
                EventSystem.current.SetSelectedGameObject(primaryLabel.GetComponentInParent<Button>().gameObject);
        }
        public void Primary()
        {
            panel.SetActive(false); Time.timeScale = 1;
            if (complete) SceneManager.LoadScene("Map");
        }
        public void ContinueExploring() { if (!IsOpen) return; if(EventSystem.current)EventSystem.current.SetSelectedGameObject(null); panel.SetActive(false); Time.timeScale = 1; }
        public void MainMenu() { Time.timeScale = 1; PlayerPrefs.Save(); SceneManager.LoadScene("Menu"); }
    }
}
