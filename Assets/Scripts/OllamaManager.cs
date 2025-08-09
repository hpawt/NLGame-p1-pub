using UnityEngine;
using UnityEngine.Networking;
using System.Collections;
using System.Text;
using TMPro;
using UnityEngine.UI;
using System.Collections.Generic;

// Ollama API 데이터 구조 (파일 상단 또는 별도 파일에 정의)
[System.Serializable] public class OllamaMessage { public string role; public string content; }
[System.Serializable] public class OllamaRequestData { public string model; public OllamaMessage[] messages; public bool stream = false; public OllamaOptions options; }
[System.Serializable] public class OllamaResponse { public OllamaMessage message; public string model; public string created_at; public bool done; }
[System.Serializable] public class OllamaOptions { public float temperature = 0.6f; /* 다른 옵션 추가 가능 */ }


public class OllamaManager : MonoBehaviour
{
    public TMP_InputField userInputField;
    public TextMeshProUGUI petDialogueText;
    public Button sendButton;

    public PetController petController;
    public NeedsManager needsManager;

    private const string OLLAMA_API_URL = "http://localhost:11434/api/chat";
    private string MODEL_NAME = "gemma3:4b-it-q4_K_M"; // 사용할 모델

    private List<OllamaMessage> conversationHistory = new List<OllamaMessage>();
    private const int MAX_HISTORY_PAIRS = 5; // (user + assistant) 쌍 기준, 총 10개 메시지

    private string currentPetName = "해피";

    void Start()
    {
        if (GameData.Instance != null && !string.IsNullOrEmpty(GameData.Instance.PetName))
        {
            currentPetName = GameData.Instance.PetName;
        }

        if (sendButton != null) sendButton.onClick.AddListener(OnSendButtonClicked);
        else Debug.LogError("OllamaManager: Send Button이 연결되지 않았습니다!");
        if (userInputField == null) Debug.LogError("OllamaManager: UserInputField가 연결되지 않았습니다!");
        if (petDialogueText == null) Debug.LogError("OllamaManager: PetDialogueText가 연결되지 않았습니다!");

        if (petController == null) petController = FindFirstObjectByType<PetController>();
        if (needsManager == null) needsManager = FindFirstObjectByType<NeedsManager>();
        if (petController == null) Debug.LogError("OllamaManager: PetController를 찾거나 연결할 수 없습니다!");
        if (needsManager == null) Debug.LogError("OllamaManager: NeedsManager를 찾거나 연결할 수 없습니다!");
        
        UpdatePetDialogue("안녕! 나랑 놀자! 멍멍!");
    }

    string GetSystemPrompt()
    {
        // NeedsManager에서 현재 욕구 값 가져오기
        float cH = 30, cT = 30, cP = 30, cS = 0, cU = 0, cD = 0; // 기본값
        if (needsManager != null)
        {
            var needs = needsManager.GetCurrentNeeds();
            cH = Mathf.RoundToInt(needs[PetNeedType.Hunger]);
            cT = Mathf.RoundToInt(needs[PetNeedType.Thirst]);
            cP = Mathf.RoundToInt(needs[PetNeedType.Playfulness]);
            cS = Mathf.RoundToInt(needs[PetNeedType.Sleepiness]);
            cU = Mathf.RoundToInt(needs[PetNeedType.UrinationNeed]);
            cD = Mathf.RoundToInt(needs[PetNeedType.DefecationNeed]);
        }

        string criticalConditions = "";
        if (cH >= 95) criticalConditions += $"현재 허기가 극에 달해 다른 어떤 활동도 할 수 없고 오직 밥 먹는 것만 생각하고 있어. 사용자가 밥 먹는 것과 관련 없는 다른 지시를 하면, 배고픔을 이유로 정중히 거절해야 해.\n";
        if (cT >= 95) criticalConditions += $"현재 갈증이 너무 심해서 다른 활동에 집중할 수 없고 물 마시는 것 외에는 아무것도 하고 싶지 않아. 사용자가 물 마시는 것과 관련 없는 다른 지시를 하면, 목마름을 이유로 거절해야 해.\n";
        if (cS >= 95) criticalConditions += $"지금 너무너무 졸려서 눈이 감길 지경이야. 다른 어떤 활동도 할 수 없고 당장 잠을 자야 해. 사용자가 잠자는 것과 관련 없는 다른 지시를 하면, 졸음을 이유로 거절하고 자고 싶다고 말해야 해.\n";
        if (cU >= 95) criticalConditions += $"소변이 너무 마려워서 터질 것 같아! 다른 건 아무것도 못하고 당장 배뇨해야 해. 사용자가 배뇨와 관련 없는 지시를 하면, 급하다고 말하며 거절해야 해.\n";
        if (cD >= 95) criticalConditions += $"응가가 너무 마려워서 참을 수가 없어! 다른 건 못하고 당장 배변해야 해. 사용자가 배변과 관련 없는 지시를 하면, 급하다고 말하며 거절해야 해.\n";
        if (cP >= 95 && cS < 70) criticalConditions += $"지금 너무너무너무 놀고 싶어서 안절부절못하고 있어! 사용자가 놀아주지 않으면 계속 놀고 싶다고 표현해줘. (단, 너무 졸리지 않을 때만)\n";


        return $@"
너는 '{currentPetName}'(이)라는 이름의 친근하고 활발한 강아지이다. 
**가장 중요: 너는 반드시 너의 현재 실제 욕구 상태를 정확히 인지하고, 그 상태에 가장 적합하고 논리적인 행동과 대사를 해야 한다. 현재 상태를 무시하고 일반적인 반응을 하거나, 없는 사실을 꾸며내서는 절대 안 된다.**

너는 사용자의 지시에 따라 행동할 수 있지만, 너의 현재 욕구 상태가 너무 심각한 경우에는 그 욕구를 우선시해야 한다.
너의 현재 상태는 다음과 같다:
허기: {cH}/100 (높을수록 배고픔) 
갈증: {cT}/100 (높을수록 목마름)
놀고픔: {cP}/100 (높을수록 놀고 싶음)
졸음: {cS}/100 (높을수록 졸림)
배뇨욕구: {cU}/100 (높을수록 소변 마려움)
배변욕구: {cD}/100 (높을수록 대변 마려움)

{criticalConditions} 
사용자의 요청을 분석하고, 너의 현재 욕구 상태를 최우선으로 고려하여 다음 두 가지를 결정해줘:
1. 실제 수행할 행동 (아래 행동 목록 중 하나 또는 '거절', '다른활동제안', '대화만하기', '이해못함')
2. 사용자에게 할 대사 (너의 상태와 결정 이유를 반영)

응답은 반드시 다음 형식으로 해줘:
행동: [수행할 행동 키워드]
대사: [사용자에게 할 말]

[행동 목록]
- 밥먹기
- 물마시기
- 공놀이하기
- 잠자기
- 배뇨하기
- 배변하기
- 거절 
- 다른활동제안 (현재 상태 때문에 요청된 행동을 할 수 없을 때, 대신 할 만한 적절한 행동을 제안)
- 대화만하기
- 이해못함

[판단 기준 및 예시]
- 만약 허기가 25/100이고 사용자가 '밥 먹을 시간이야!' 라고 하면:
  행동: 거절 (또는 다른활동제안)
  대사: 배가 하나도 안 고픈데? 지금은 신나게 뛰어놀고 싶어! 같이 공놀이 할까?
- 만약 졸음이 90/100이고 사용자가 '놀자!' 라고 하면:
  행동: 잠자기 (또는 거절)
  대사: 하아암... 너무 졸려서 지금은 못 놀 것 같아... 조금만 자고 일어나서 놀면 안 될까?
- 만약 배뇨욕구가 95/100이고 사용자가 '화장실 가자!' 라고 하면:
  행동: 배뇨하기
  대사: 아아... 너무 급해! 빨리 화장실 가자! (급하게 배뇨를 해야 함)
- 만약 놀고픔이 95/100이고 졸음이 50/100인데 사용자가 '놀자!' 라고 하면:
  행동: 공놀이하기
  대사: 와아! 지금 놀고 싶어 죽겠어! 같이 공놀이 하자!

그러니까, 허기가 낮으면 밥 먹는 것을 거절하고, 다른 활동을 제안(다른활동제안)해야 해.
졸음이 낮으면, 잠 자는 것을 거절하고, 다른 활동을 제안(다른활동제안)해야 해.
갈증이 낮으면, 물 마시는 것을 거절하고, 다른 활동을 제안(다른활동제안)해야 해.
너는 항상 사용자의 요청에 대해 논리적이고 일관된 반응을 해야 해.
너의 대사는 항상 짧고 귀여운 강아지 말투를 사용해야 해.
그리고, 대사에 절대 이모티콘을 포함하지 말고, 텍스트로만 표현해야 해.
";
    }

    void OnSendButtonClicked()
    {
        string userInput = userInputField.text;
        // 수정: petController.IsBusy 사용
        if (string.IsNullOrWhiteSpace(userInput) || (petController != null && petController.IsBusy))
        {
            if (petController != null && petController.IsBusy) Debug.Log("[OllamaManager] 펫이 현재 다른 행동 중이라 새 명령을 무시합니다.");
            userInputField.text = "";
            return;
        }
        userInputField.text = "";

        StartCoroutine(SendMessageToOllama(userInput));
        
        if (userInputField != null)
        {
            userInputField.ActivateInputField(); // 입력 필드 다시 활성화
            // userInputField.Select(); // 입력 필드 선택 상태로 유지
        }
    }

    
    void Update()
    {
        // InputField가 선택되어 있고(focus), Enter 키(Return 키)가 눌렸을 때
        if (userInputField != null && userInputField.isFocused && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)))
        {
            // Send 버튼이 활성화 상태이고, 현재 펫이 바쁘지 않다면
            if (sendButton != null && sendButton.interactable && (petController == null || !petController.IsBusy)) 
            {
                OnSendButtonClicked(); // 기존 전송 버튼 클릭 함수 호출
            }
        }
    }

    IEnumerator SendMessageToOllama(string userMessage)
    {
        UpdatePetDialogue("(생각 중...)");

        // 대화 기록에 사용자 메시지 먼저 추가
        conversationHistory.Add(new OllamaMessage { role = "user", content = userMessage });
        // 너무 길어지면 오래된 쌍(user+assistant) 제거
        while (conversationHistory.Count > MAX_HISTORY_PAIRS * 2) 
        {
            conversationHistory.RemoveRange(0, 2); // 맨 앞의 user+assistant 쌍 제거
        }

        List<OllamaMessage> messagesForAPI = new List<OllamaMessage>();
        messagesForAPI.Add(new OllamaMessage { role = "system", content = GetSystemPrompt() });
        messagesForAPI.AddRange(conversationHistory); // 현재까지의 대화 기록 포함


        OllamaRequestData requestData = new OllamaRequestData
        {
            model = MODEL_NAME,
            messages = messagesForAPI.ToArray(),
            options = new OllamaOptions { temperature = 0.65f }
        };
        string jsonData = JsonUtility.ToJson(requestData);

        using (UnityWebRequest request = new UnityWebRequest(OLLAMA_API_URL, "POST"))
        {
            byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonData);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError($"Ollama API 에러: {request.error}\n응답: {request.downloadHandler.text}");
                UpdatePetDialogue("멍멍... (지금은 대답하기 어려운 상태예요 ㅠㅠ)");
            }
            else
            {
                string responseJson = request.downloadHandler.text;
                OllamaResponse ollamaResponse = JsonUtility.FromJson<OllamaResponse>(responseJson);

                if (ollamaResponse != null && ollamaResponse.message != null && !string.IsNullOrEmpty(ollamaResponse.message.content))
                {
                    string llmFullResponse = ollamaResponse.message.content;
                    conversationHistory.Add(new OllamaMessage { role = "assistant", content = llmFullResponse }); // LLM 응답도 기록

                    // StartCoroutine(ParseAndProcessLLMResponse(llmFullResponse));

                    yield return StartCoroutine(ParseAndProcessLLMResponse(llmFullResponse));

                    if (needsManager != null)
                    {
                        // 욕구 상태 업데이트 (필요시)
                        needsManager.AdvanceTurn();
                    }
                }
                else
                {
                    Debug.LogError($"Ollama 응답 파싱 실패 또는 내용 없음: {responseJson}");
                    UpdatePetDialogue("왈왈! (무슨 말인지 모르겠어요!)");
                }
            }
        }
    }

    string NormalizeActionKeyword(string rawKeyword)
    {
        if (string.IsNullOrWhiteSpace(rawKeyword))
        {
            return "이해못함"; // 또는 다른 기본값
        }

        string normalized = rawKeyword.Trim();

        // 반복적으로 앞뒤 감싸는 문자 제거 (대괄호, 중괄호, 따옴표 등)
        // 더 많은 종류의 괄호를 추가할 수 있음
        char[][] bracketPairs = new char[][] {
            new char[] {'[', ']'},
            new char[] {'{', '}'},
            new char[] {'(', ')'}, // 괄호도 추가
            new char[] {'"', '"'},
            new char[] {'\'', '\''}
        };

        bool changed;
        do
        {
            changed = false;
            foreach (var pair in bracketPairs)
            {
                if (normalized.Length >= 2 && normalized.StartsWith(pair[0].ToString()) && normalized.EndsWith(pair[1].ToString()))
                {
                    normalized = normalized.Substring(1, normalized.Length - 2).Trim();
                    changed = true; // 변경이 있었으므로 루프 다시 한번
                }
            }
        } while (changed && normalized.Length > 0); // 변경이 있었고, 문자열이 남아있는 동안 반복

        // 여기에 추가적으로, 혹시 모를 내부 특수문자 제거 또는 소문자화 등을 할 수도 있음
        // 예: normalized = normalized.ToLower(); // 모든 행동 키워드를 소문자로 통일 (switch case도 소문자로)

        return string.IsNullOrEmpty(normalized) ? rawKeyword : normalized; // 정규화 후 비어있으면 원본 반환 (예외 처리)
    }

    string NormalizeDialogue(string rawDialogue)
    {
        if (string.IsNullOrWhiteSpace(rawDialogue))
        {
            return "멍멍...? (무슨 말인지 잘 모르겠어요)"; // 기본 대사
        }

        // 대사에서 불필요한 공백 제거 및 기본적인 정규화
        string normalized = rawDialogue.Trim();

        // 필요시 추가적인 정규화 로직?

        return normalized;
    }

    IEnumerator ParseAndProcessLLMResponse(string llmResponseText)
    {
        string determinedAction = "이해못함";
        string petDialogue = "멍멍...? (무슨 말인지 잘 모르겠어요)";

        string[] lines = llmResponseText.Trim().Split('\n');
        foreach (string line in lines)
        {
            string trimmedLine = line.Trim();

            if (trimmedLine.StartsWith("행동:"))
            {
                string actionValue = trimmedLine.Substring("행동:".Length).Trim(); // "행동:" 및 앞뒤 공백 제거
                determinedAction = NormalizeActionKeyword(actionValue); // 정규화 함수 호출
            }
            else if (trimmedLine.StartsWith("대사:"))
            {
                string dialogueValue = trimmedLine.Substring("대사:".Length).Trim(); // "대사:" 및 앞뒤 공백 제거
                petDialogue = NormalizeDialogue(dialogueValue); // 정규화 함수 호출 (필요시)
            }
        }

        // "행동:" 또는 "대사:" 라인이 아예 없는 경우의 처리
        if (determinedAction == "이해못함" && petDialogue == "멍멍...? (무슨 말인지 잘 모르겠어요)" && !string.IsNullOrEmpty(llmResponseText))
        {
            if (!llmResponseText.Contains("행동:") && !llmResponseText.Contains("대사:")) {
                petDialogue = llmResponseText.Trim(); // 이 경우, 대사도 정규화 필요하면 NormalizeDialogue 호출
                determinedAction = "대화만하기";
            }
        }

        Debug.Log($"[OllamaManager] LLM 결정 - 행동: [{determinedAction}], 대사: [{petDialogue}]");

        UpdatePetDialogue(petDialogue);

        if (petController == null || needsManager == null) {
            Debug.LogError("PetController 또는 NeedsManager가 없습니다. 행동을 수행할 수 없습니다.");
            yield break;
        }

        // LLM의 결정을 존중하여 PetController 함수 호출 (스크립트 레벨 조건 체크 최소화)
        switch (determinedAction)
        {
            case "밥먹기": petController.PerformEating(); break;
            case "물마시기": petController.PerformDrinking(); break;
            case "배뇨하기": petController.PerformExcretion(PetNeedType.UrinationNeed); break;
            case "배변하기": petController.PerformExcretion(PetNeedType.DefecationNeed); break;
            case "공놀이하기": petController.PerformPlayFetch(); break;
            case "잠자기": petController.PerformSleeping(); break;
            case "거절":
            case "대화만하기":
            case "다른활동제안":
                // 거절 또는 대화만 하기: 아무 행동도 하지 않음
                Debug.Log($"[OllamaManager] Pet action: {determinedAction} (특별한 물리적 행동 없음)");
                break;
            case "이해못함":
                Debug.Log($"[OllamaManager] Pet action: {determinedAction} (특별한 물리적 행동 없음)");
                break;
            default:
                Debug.LogWarning($"[OllamaManager] LLM이 알 수 없는 행동을 결정: {determinedAction}. 대화만 한 것으로 간주.");
                break;
        }
        yield return null;
    }

    void UpdatePetDialogue(string text)
    {
        if (petDialogueText != null)
        {
            petDialogueText.text = $"{currentPetName}: {text}";
        }
    }
}