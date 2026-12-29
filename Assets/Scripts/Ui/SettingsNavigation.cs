using UnityEngine;
using UnityEngine.UI;

public class SettingsNavigation : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private GameObject menuContent;
    [SerializeField] private GameObject settingsPanel;

    [Header("Navigation")]
    [SerializeField] private Selectable settingsButton;
    [SerializeField] private Selectable firstSettingsControl;

    private void Awake()
    {
        settingsPanel.SetActive(false);
    }

    public void OpenSettings()
    {
        menuContent.SetActive(false);
        settingsPanel.SetActive(true);

        firstSettingsControl.Select();
    }

    public void CloseSettings()
    {
        settingsPanel.SetActive(false);
        menuContent.SetActive(true);

        settingsButton.Select();
    }
}