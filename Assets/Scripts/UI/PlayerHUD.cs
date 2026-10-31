using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PlayerHUD : MonoBehaviour
{
    [Header("Player")]
    [SerializeField] private Health playerHealth;

    [Header("Health UI")]
    [SerializeField] private Slider healthBar;
    [SerializeField] private TMP_Text healthText;

    [Header("Equipment UI")]
    [SerializeField] private TMP_Text weaponText;
    [SerializeField] private PlayerEquipment equipment;

    [Header("Notification UI")]
    [SerializeField] private GameObject notificationPanel;
    [SerializeField] private TMP_Text notificationText;

    [Header("Character Panel")]
    [SerializeField] private GameObject characterPanel;
    [SerializeField] private TMP_Text characterInfo;

    private Coroutine notificationCoroutine;

    private void Start()
    {
        if (playerHealth == null) playerHealth = FindObjectOfType<Health>();
        if (playerHealth != null)
        {
            playerHealth.HealthChanged += UpdateHealth;
            UpdateHealth(playerHealth.CurrentHealth, playerHealth.MaxHealth);
            playerHealth.Died += OnPlayerDied;
        }
        if (characterPanel != null) characterPanel.SetActive(false);
        if (notificationPanel != null) notificationPanel.SetActive(false);
        UpdateCharacterInfo();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Tab) && characterPanel != null)
        {
            characterPanel.SetActive(!characterPanel.activeSelf);
            if (characterPanel.activeSelf) UpdateCharacterInfo();
        }

        if (weaponText != null && equipment != null)
        {
            if (equipment.currentItem == PlayerEquipment.EquippedItem.Sword) weaponText.text = "В руках: Меч";
            else if (equipment.currentItem == PlayerEquipment.EquippedItem.GrappleHook) weaponText.text = "В руках: Крюк";
            else if (equipment.currentItem == PlayerEquipment.EquippedItem.Gun) weaponText.text = "В руках: Бластер";
        }
    }

    private void UpdateHealth(float current, float maximum)
    {
        if (healthBar != null) { healthBar.maxValue = maximum; healthBar.value = current; }
        if (healthText != null) healthText.text = Mathf.CeilToInt(current) + " / " + Mathf.CeilToInt(maximum);
        if (characterPanel != null && characterPanel.activeSelf) UpdateCharacterInfo();
    }

    private void UpdateCharacterInfo()
    {
        if (characterInfo == null || playerHealth == null) return;
        characterInfo.text = "ПЕРСОНАЖ\n\n" +
            "Здоровье: " + Mathf.CeilToInt(playerHealth.CurrentHealth) + " / " + Mathf.CeilToInt(playerHealth.MaxHealth) + "\n\n" +
            "Управление:\n1 - Меч\n2 - Крюк\n3 - Бластер\nЛКМ - Действие";
    }

    public void ShowNotification(string message)
    {
        if (notificationPanel == null || notificationText == null) return;
        if (notificationCoroutine != null) StopCoroutine(notificationCoroutine);
        notificationCoroutine = StartCoroutine(NotificationRoutine(message));
    }

    private IEnumerator NotificationRoutine(string message)
    {
        notificationText.text = message;
        notificationPanel.SetActive(true);
        yield return new WaitForSeconds(3f);
        notificationPanel.SetActive(false);
        notificationCoroutine = null;
    }

    private void OnPlayerDied()
    {
        if (healthText != null) healthText.text = "0 / " + Mathf.CeilToInt(playerHealth.MaxHealth);
    }

    private void OnDestroy()
    {
        if (playerHealth != null)
        {
            playerHealth.HealthChanged -= UpdateHealth;
            playerHealth.Died -= OnPlayerDied;
        }
    }
}