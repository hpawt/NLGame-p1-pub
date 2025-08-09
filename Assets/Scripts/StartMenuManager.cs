using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using UnityEngine.UI;

public class StartMenuManager : MonoBehaviour
{
    public TMP_InputField nameInputField;
    public Button playButton;
    public TextMeshProUGUI titleText; // 선택 사항

    public string mainGameSceneName = "MainScene"; // 실제 메인 게임 씬 이름

    void Start()
    {
        if (titleText != null)
        {
            titleText.text = "AI Pet"; // 원하는 게임 제목
        }

        if (playButton != null)
            {
                playButton.onClick.AddListener(OnPlayButtonClicked);
            }
            else
            {
                Debug.LogError("StartMenuManager: Play Button이 연결되지 않았습니다!");
            }

        if (nameInputField == null)
        {
            Debug.LogError("StartMenuManager: Name InputField가 연결되지 않았습니다!");
        }
        else
        {
            // 이전에 저장된 이름이 있다면 불러와서 표시 (선택 사항, 지금은 GameData를 사용하므로 PlayerPrefs는 보조)
            nameInputField.text = PlayerPrefs.GetString("PetName_Backup", ""); 
        }

        // GameData 오브젝트가 없다면 생성 (씬에 미리 배치하는 것이 더 좋음)
        if (GameData.Instance == null)
        {
            GameObject gameDataObj = new GameObject("GameDataObject");
            gameDataObj.AddComponent<GameData>();
            Debug.Log("GameData 오브젝트를 동적으로 생성했습니다.");
        }
    }

    void OnPlayButtonClicked()
    {
        string petName = nameInputField.text;

        if (string.IsNullOrWhiteSpace(petName))
        {
            Debug.LogWarning("펫 이름이 입력되지 않았습니다. 기본 이름 '해피'를 사용합니다.");
            petName = "해피";
        }

        // GameData 싱글톤 인스턴스에 펫 이름 저장
        if (GameData.Instance != null)
        {
            GameData.Instance.PetName = petName;
            Debug.Log($"펫 이름 '{petName}'(으)로 GameData에 설정됨.");
        }
        else
        {
            Debug.LogError("GameData 인스턴스를 찾을 수 없습니다! 먼저 GameData 오브젝트를 씬에 배치하거나 생성해야 합니다.");
            // 비상시 PlayerPrefs 사용 (선택적)
            PlayerPrefs.SetString("PetName_Backup", petName);
            PlayerPrefs.Save();
        }
        
        // 메인 게임 씬 로드 (Build Settings에 MainScene이 추가되어 있어야 함)
        SceneManager.LoadScene(mainGameSceneName);
    }
}