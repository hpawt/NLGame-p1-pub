using UnityEngine;
using System.Collections.Generic; // List, Dictionary 사용
using System.Linq; // Max() 사용

public enum PetNeedType
{
    Hunger,
    Thirst,
    Playfulness,
    Sleepiness,
    UrinationNeed,
    DefecationNeed
}

public class NeedsManager : MonoBehaviour
{
    public GameObject petObject; // Inspector에서 펫 오브젝트 연결
    private Renderer petRenderer;
    private Material petMaterialInstance;
    private Color originalPetColor = Color.white;

    // 욕구 값 (0: 매우 양호, 100: 매우 시급)
    public float hunger;
    public float thirst;
    public float playfulness;     // 높을수록 놀고 싶어함 (심심함의 반대 개념)
    public float urinationNeed;
    public float defecationNeed;
    public float sleepiness;       // 높을수록 졸림

    public const float MAX_NEED_VALUE = 100f;
    public const float MIN_NEED_VALUE = 0f;

    private float peeIncreaseTimer = 0f;
    private float pooIncreaseTimer = 0f;
    private const float NEED_INCREASE_DURATION = 20.0f;
    private const float BLADDER_INCREASE_RATE = 0.4f;

    // 색상 변화 관련 (Moderate는 중간 주의, High는 높은 주의/위험)
    private Color colorSatisfied; // 모든 욕구가 양호할 때 (originalPetColor로 설정됨)
    private Color colorModerateWarning = Color.yellow;
    private Color colorHighWarning = new Color(1f, 0.5f, 0f); // 주황색
    private Color colorCritical = Color.red;
    
    private float thresholdSatisfiedMax = 30f;      // 이 값 이하일 때 만족 색상
    private float thresholdModerateWarningMax = 70f; // 이 값 이하일 때 중간 주의 색상으로 점진적 변화
    private float thresholdHighWarningMax = 90f;    // 이 값 이하일 때 높은 주의 색상으로 점진적 변화 (90 이상은 Critical)


    void Start()
    {
        InitializeNeeds(); // 초기값 설정 함수 호출

        if (petObject != null)
        {
            petRenderer = petObject.GetComponent<Renderer>();
            if (petRenderer != null)
            {
                petMaterialInstance = new Material(petRenderer.material);
                if (petMaterialInstance.HasProperty("_BaseColor"))
                {
                    originalPetColor = petMaterialInstance.GetColor("_BaseColor");
                }
                else
                {
                    originalPetColor = petMaterialInstance.color;
                }
                petRenderer.material = petMaterialInstance;
                colorSatisfied = originalPetColor; // 가장 양호할 때 원래 펫 색상 사용
            }
            else Debug.LogError("NeedsManager: Pet 오브젝트에 Renderer 컴포넌트가 없습니다!");
        }
        else Debug.LogError("NeedsManager: Pet 오브젝트가 연결되지 않았습니다!");

        UpdatePetColor();
    }

    void InitializeNeeds()
    {
        hunger = 30f;
        thirst = 30f;
        playfulness = 30f;
        urinationNeed = 0f;
        defecationNeed = 0f;
        sleepiness = 0f;
    }

    void Update()
    {
        // 시간에 따른 자동 변화
        // hunger = Mathf.Min(MAX_NEED_VALUE, hunger + 0.3f * Time.deltaTime);
        // thirst = Mathf.Min(MAX_NEED_VALUE, thirst + 0.3f * Time.deltaTime);
        // playfulness = Mathf.Min(MAX_NEED_VALUE, playfulness + 0.4f * Time.deltaTime);
        // sleepiness = Mathf.Min(MAX_NEED_VALUE, sleepiness + 0.1f * Time.deltaTime);

        // 배뇨/배변 욕구 증가는 유지
        if (peeIncreaseTimer > 0)
        {
            urinationNeed = Mathf.Min(MAX_NEED_VALUE, urinationNeed + BLADDER_INCREASE_RATE * Time.deltaTime);
            peeIncreaseTimer -= Time.deltaTime;
            if (peeIncreaseTimer <= 0) peeIncreaseTimer = 0;
        }

        if (pooIncreaseTimer > 0)
        {
            defecationNeed = Mathf.Min(MAX_NEED_VALUE, defecationNeed + BLADDER_INCREASE_RATE * Time.deltaTime);
            pooIncreaseTimer -= Time.deltaTime;
            if (pooIncreaseTimer <= 0) pooIncreaseTimer = 0;
        }
        UpdatePetColor();
    }

    public void AdvanceTurn() // 또는 ProcessUserInteraction() 등 적절한 이름으로
    {
    // "한 턴"당 욕구 변화량 (이 값들은 튜닝 필요)
    float hungerIncreasePerTurn = 1.5f; // 예: 이전 0.3/초 * 5초 = 1.5
    float thirstIncreasePerTurn = 1.5f;
    float playfulnessIncreasePerTurn = 2.0f; // 예: 이전 0.4/초 * 5초 = 2.0
    float sleepinessIncreasePerTurn = 0.5f;  // 예: 이전 0.1/초 * 5초 = 0.5

    hunger = Mathf.Min(MAX_NEED_VALUE, hunger + hungerIncreasePerTurn);
    thirst = Mathf.Min(MAX_NEED_VALUE, thirst + thirstIncreasePerTurn);
    playfulness = Mathf.Min(MAX_NEED_VALUE, playfulness + playfulnessIncreasePerTurn);
    sleepiness = Mathf.Min(MAX_NEED_VALUE, sleepiness + sleepinessIncreasePerTurn);

    Debug.Log($"[NeedsManager] 턴 진행. 욕구 업데이트: 허기({hunger}), 갈증({thirst}), 놀고픔({playfulness}), 졸음({sleepiness})");
    // UpdatePetColor(); // Update()에서 이미 호출하고 있으므로 중복 호출 필요 없을 수 있음.
                      // 하지만 즉각적인 색상 반영을 원하면 여기서도 호출.
    }

    public Dictionary<PetNeedType, float> GetCurrentNeeds() // OllamaManager에서 사용
    {
        return new Dictionary<PetNeedType, float>
        {
            { PetNeedType.Hunger, hunger },
            { PetNeedType.Thirst, thirst },
            { PetNeedType.Playfulness, playfulness },
            { PetNeedType.Sleepiness, sleepiness },
            { PetNeedType.UrinationNeed, urinationNeed },
            { PetNeedType.DefecationNeed, defecationNeed }
        };
    }

    // --- 욕구 변경 함수들 (PetController가 행동 완료 후 호출) ---
    public void DrankWater()
    {
        thirst = Mathf.Max(MIN_NEED_VALUE, thirst - 70f);
        peeIncreaseTimer = NEED_INCREASE_DURATION;
        Debug.Log("[NeedsManager] 물 마심 완료. 갈증 감소, 배뇨 증가 타이머 시작.");
    }

    public void AteFood()
    {
        hunger = Mathf.Max(MIN_NEED_VALUE, hunger - 70f);
        sleepiness = Mathf.Min(MAX_NEED_VALUE, sleepiness + 10f);
        pooIncreaseTimer = NEED_INCREASE_DURATION;
        Debug.Log("[NeedsManager] 밥 먹음 완료. 허기 감소, 졸음 증가, 배변 증가 타이머 시작.");
    }

    public void DidUrinate() { urinationNeed = MIN_NEED_VALUE; Debug.Log("[NeedsManager] 배뇨 완료."); }
    public void DidDefecate() { defecationNeed = MIN_NEED_VALUE; Debug.Log("[NeedsManager] 배변 완료."); }

    public void Played()
    {
        playfulness = Mathf.Max(MIN_NEED_VALUE, playfulness - 60f);
        sleepiness = Mathf.Min(MAX_NEED_VALUE, sleepiness + 20f);
        hunger = Mathf.Min(MAX_NEED_VALUE, hunger + 10f);
        Debug.Log("[NeedsManager] 놀이 완료. 놀고픔 감소, 졸음/허기 증가.");
    }

    public void Slept()
    {
        sleepiness = Mathf.Max(MIN_NEED_VALUE, sleepiness - 80f);
        hunger = Mathf.Min(MAX_NEED_VALUE, hunger + 5f);
        thirst = Mathf.Min(MAX_NEED_VALUE, thirst + 5f);
        Debug.Log("[NeedsManager] 수면 완료. 졸음 감소, 허기/갈증 약간 증가.");
    }

    void UpdatePetColor()
    {
        if (petMaterialInstance == null) return;

        var needsValues = new List<float>
        {
            hunger, thirst, playfulness, sleepiness, urinationNeed, defecationNeed
        };
        float mostUrgentValue = needsValues.Count > 0 ? needsValues.Max() : 0f;

        Color targetColor;
        if (mostUrgentValue <= thresholdSatisfiedMax) // 예: 30 이하
        {
            targetColor = colorSatisfied;
        }
        else if (mostUrgentValue <= thresholdModerateWarningMax) // 예: 30 초과 70 이하
        {
            float t = (mostUrgentValue - thresholdSatisfiedMax) / (thresholdModerateWarningMax - thresholdSatisfiedMax);
            targetColor = Color.Lerp(colorSatisfied, colorModerateWarning, t);
        }
        else if (mostUrgentValue <= thresholdHighWarningMax) // 예: 70 초과 90 이하
        {
            float t = (mostUrgentValue - thresholdModerateWarningMax) / (thresholdHighWarningMax - thresholdModerateWarningMax);
            targetColor = Color.Lerp(colorModerateWarning, colorHighWarning, t);
        }
        else // 예: 90 초과 (매우 시급)
        {
            float t = (mostUrgentValue - thresholdHighWarningMax) / (MAX_NEED_VALUE - thresholdHighWarningMax);
            t = Mathf.Clamp01(t); // 0~1 사이로 보정 (100을 넘을 경우 대비)
            targetColor = Color.Lerp(colorHighWarning, colorCritical, t);
        }

        if (petMaterialInstance.HasProperty("_BaseColor"))
        {
            petMaterialInstance.SetColor("_BaseColor", targetColor);
        }
        else
        {
            petMaterialInstance.color = targetColor;
        }
    }
}