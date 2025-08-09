using UnityEngine;

public class GameData : MonoBehaviour
{
    public static GameData Instance { get; private set; }
    public string PetName { get; set; }

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else if (Instance != this) // 이미 인스턴스가 있고, 현재 인스턴스와 다르면
        {
            Destroy(gameObject); // 중복 생성 방지
        }
    }
}