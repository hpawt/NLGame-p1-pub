using UnityEngine;
using System.Collections;
using Controller;
// using System.Numerics; // UnityEngine.Vector3와 충돌 방지지
using Unity.VisualScripting; // CreatureMover.cs가 있는 네임스페이스

public class PetController : MonoBehaviour
{
    public GameObject waterBowlPrefab;
    public GameObject foodBowlPrefab;
    public GameObject peePadPrefab;
    public GameObject ballPrefab;
    public GameObject zzzEffectPrefab;

    public Transform itemSpawnPoint;
    public Transform ballThrowDestination;

    private Vector3 originalPosition;
    private Quaternion originalRotation;

    public NeedsManager needsManager; // Inspector에서 연결 또는 Start에서 Find

    private Coroutine currentActionCoroutine; // 현재 진행 중인 행동 코루틴 참조 (동시 행동 방지)
    public bool IsBusy { get { return currentActionCoroutine != null; } } // 현재 행동 중인지 확인하는 프로퍼티 (Read-Only)

    private CreatureMover creatureMover; // CreatureMover 참조
    public float moveSpeed = 1.0f; // CreatureMover의 WalkSpeed에 대응
    public float runSpeedMultiplier = 2f; // 걷기 속도 대비 달리기 속도 배수
    public float rotationSpeed = 360f; // 초당 회전 속도 (도 단위)

    void Start()
    {
        originalPosition = transform.position;
        originalRotation = transform.rotation;

        creatureMover = GetComponent<CreatureMover>();
        if (creatureMover == null)
        {
            Debug.LogError("PetController: CreatureMover 컴포넌트를 찾을 수 없습니다! 이동 및 Animation이 작동하지 않습니다.");
            return;
        }

        if (needsManager == null) needsManager = FindFirstObjectByType<NeedsManager>();
        if (needsManager == null) Debug.LogError("PetController: NeedsManager를 찾을 수 없습니다!");

        // Prefab 연결 확인 (오류 로그만 남기고 게임이 멈추지는 않도록)
        if (waterBowlPrefab == null) Debug.LogError("PetController: waterBowlPrefab이 연결되지 않았습니다!");
        if (foodBowlPrefab == null) Debug.LogError("PetController: foodBowlPrefab이 연결되지 않았습니다!");
        if (peePadPrefab == null) Debug.LogError("PetController: peePadPrefab이 연결되지 않았습니다!");
        if (ballPrefab == null) Debug.LogError("PetController: ballPrefab이 연결되지 않았습니다!");
        if (zzzEffectPrefab == null) Debug.LogError("PetController: zzzEffectPrefab이 연결되지 않았습니다!");

        if (itemSpawnPoint == null)
        {
            Debug.LogWarning("PetController: itemSpawnPoint가 설정되지 않았습니다. 펫 위치 기준으로 생성됩니다.");
            // itemSpawnPoint를 위한 빈 GameObject를 펫의 자식으로 만들고 위치를 조정하는 것이 좋음
            GameObject defaultSpawnPoint = new GameObject("DefaultItemSpawnPoint");
            defaultSpawnPoint.transform.SetParent(transform);
            defaultSpawnPoint.transform.localPosition = new Vector3(0, 0, 0.7f); // 펫 앞 적당한 위치
            itemSpawnPoint = defaultSpawnPoint.transform;
        }
    }

    // --- 행동 시작 함수들 (OllamaManager가 호출) ---
    public void PerformDrinking() { TryStartAction(DrinkingRoutine()); }
    public void PerformEating() { TryStartAction(EatingRoutine()); }
    public void PerformExcretion(PetNeedType excretionType) { TryStartAction(ExcretionRoutine(excretionType)); }
    public void PerformPlayFetch() { TryStartAction(PlayFetchRoutine()); }
    public void PerformSleeping() { TryStartAction(SleepingRoutine()); }

    void TryStartAction(IEnumerator routine)
    {
        if (currentActionCoroutine != null)
        {
            Debug.Log("[PetController] 펫이 다른 행동 중입니다. 새 행동을 시작할 수 없습니다.");
            // OllamaManager에게 현재 바쁘다는 피드백을 줄 수 있는 방법 고려 (예: bool IsBusy 반환)
            return;
        }
        currentActionCoroutine = StartCoroutine(ExecuteAction(routine));
    }

    IEnumerator ExecuteAction(IEnumerator routine)
    {
        Debug.Log($"[PetController] 행동 시작: {routine.ToString()}");
        yield return StartCoroutine(routine);
        Debug.Log($"[PetController] 행동 완료: {routine.ToString()}");
        currentActionCoroutine = null;
    }


    // --- 실제 행동 코루틴들 ---
    IEnumerator DrinkingRoutine()
    {
        GameObject bowl = Instantiate(waterBowlPrefab, itemSpawnPoint.position, Quaternion.identity);
        yield return StartCoroutine(MoveToTarget(bowl.transform.position));
        yield return new WaitForSeconds(2.0f); // 물 마시는 시간
        Destroy(bowl);
        yield return StartCoroutine(MoveToTarget(originalPosition, true));
        if (needsManager != null) needsManager.DrankWater();
    }

    IEnumerator EatingRoutine()
    {
        GameObject bowl = Instantiate(foodBowlPrefab, itemSpawnPoint.position, Quaternion.identity);
        yield return StartCoroutine(MoveToTarget(bowl.transform.position));
        yield return new WaitForSeconds(2.5f); // 밥 먹는 시간
        Destroy(bowl);
        yield return StartCoroutine(MoveToTarget(originalPosition, true));
        if (needsManager != null) needsManager.AteFood();
    }

    IEnumerator ExcretionRoutine(PetNeedType excretionType)
    {
        GameObject pad = Instantiate(peePadPrefab, itemSpawnPoint.position, peePadPrefab.transform.rotation); // Prefab의 원래 회전값 사용
        Vector3 targetPadPos = pad.transform.position + pad.transform.up * 0.05f; // 패드 표면 살짝 위
        yield return StartCoroutine(MoveToTarget(targetPadPos));
        yield return new WaitForSeconds(2.0f); // 배변 시간
        Destroy(pad);
        yield return StartCoroutine(MoveToTarget(originalPosition, true));
        if (needsManager != null)
        {
            if (excretionType == PetNeedType.UrinationNeed) needsManager.DidUrinate();
            else if (excretionType == PetNeedType.DefecationNeed) needsManager.DidDefecate();
        }
    }

    IEnumerator PlayFetchRoutine()
    {
        if (ballPrefab == null) { currentActionCoroutine = null; yield break; }

        Vector3 ballSpawnPos = transform.position + transform.forward * 1.2f + transform.up * 0.5f;
        GameObject ball = Instantiate(ballPrefab, ballSpawnPos, Quaternion.identity);
        
        Vector3 targetDest = (ballThrowDestination != null) ? ballThrowDestination.position : originalPosition + Vector3.forward * 5f; // 원래 위치 기준 앞으로
        targetDest.y = ball.transform.localScale.y / 2f; // 공이 바닥에 있도록 (공의 반지름만큼 위)

        float throwDuration = 0.7f;
        float elapsedTime = 0f;
        Vector3 initialBallPos = ball.transform.position;
        while (elapsedTime < throwDuration)
        {
            ball.transform.position = Vector3.Lerp(initialBallPos, targetDest, elapsedTime / throwDuration);
            elapsedTime += Time.deltaTime;
            yield return null;
        }
        ball.transform.position = targetDest;

        yield return StartCoroutine(MoveToTarget(ball.transform.position));

        ball.transform.SetParent(transform);
        ball.transform.localPosition = new Vector3(0, 0.4f, 0.6f); // 펫 입 근처 (실린더 스케일 고려)
        
        yield return StartCoroutine(MoveToTarget(originalPosition, true));
        Destroy(ball);
        if (needsManager != null) needsManager.Played();
    }

    IEnumerator SleepingRoutine()
    {
        GameObject zzz = null;
        if (zzzEffectPrefab != null)
        {
            // 펫의 머리 위쪽에 ZZZ 이펙트 생성 (펫의 스케일과 회전 고려)
            float petHeight = GetComponent<Collider>()?.bounds.size.y ?? transform.localScale.y;
            Vector3 zzzPos = transform.position + transform.up * (petHeight * 0.6f) + transform.forward * 0.1f ; 
            zzz = Instantiate(zzzEffectPrefab, zzzPos, zzzEffectPrefab.transform.rotation); // Prefab의 원래 회전값 사용
            zzz.transform.SetParent(transform); // 펫을 따라다니도록
        }
        
        Quaternion preSleepRotation = transform.rotation;
        // 자는 모션 (예: 옆으로 눕기 - 실린더가 X축 기준으로 회전된 경우 Z축 회전)
        // transform.Rotate(0, 0, 90f); // 이 방식은 현재 방향에 상대적으로 회전. 절대값으로 설정하는 것이 나을 수 있음.
        // 예: transform.rotation = Quaternion.Euler(originalRotation.eulerAngles.x, originalRotation.eulerAngles.y, 90f); (눕는 각도 조절 필요)

        yield return new WaitForSeconds(5.0f);

        // transform.rotation = preSleepRotation; // 원래 방향으로 복귀
        if (zzz != null) Destroy(zzz);
        if (needsManager != null) needsManager.Slept();
    }

    IEnumerator MoveToTarget(Vector3 targetPosition, bool faceOriginalDirectionAtEnd = false)
    {
        Debug.Log($"[PetController] MoveToTarget 시작: {targetPosition.ToString("F2")}");
        if (creatureMover == null)
        {
            Debug.LogError("PetController: CreatureMover가 설정되지 않았습니다! 이동 및 이동 Animation이 불가능합니다.");
            currentActionCoroutine = null; // Coroutine 종료
            yield break;
        }

        float stopDistance = 0.3f; // 멈추는 거리 (오브젝트 크기에 따라 조절)
        int safetyBreak = 0;
        bool isRunning = false;

        Vector3 currentPosXZ = new Vector3(transform.position.x, 0, transform.position.z);
        Vector3 targetPosXZ = new Vector3(targetPosition.x, 0, targetPosition.z);

        while (Vector3.Distance(currentPosXZ, targetPosXZ) > stopDistance && safetyBreak <= 1000)
        {
            safetyBreak++;
            Vector3 directionToTarget = (targetPosition - transform.position).normalized;
            directionToTarget.y = 0; // Y축은 무시하고 XZ 평면에서만 이동

            Vector2 moveAxis = Vector2.up;
            creatureMover.SetInput(moveAxis, targetPosition, isRunning, false); // CreatureMover에 입력 전달

            currentPosXZ.x = transform.position.x;
            currentPosXZ.z = transform.position.z;

            yield return null; // 매 프레임마다 업데이트
        }

        creatureMover.SetInput(Vector2.zero, transform.position + transform.forward, false, false); // 이동 멈춤
        // transform.position = new Vector3(targetPosition.x, transform.position.y, targetPosition.z); // 정확히 목표 X, Z에 도착, CreatureMover가 이동하므로 필요 없음
        Debug.Log($"[PetController] MoveToTarget 완료 (목표 지점 근처 도달 또는 safetyBreak): {transform.position.ToString("F2")}");

        if (faceOriginalDirectionAtEnd)
        {
            // 원래 방향으로 회전
            Vector3 lookAtOriginalDir = originalPosition - transform.forward;
            creatureMover.SetInput(Vector2.zero, originalPosition + originalRotation * Vector3.forward, false, false); // 원래 위치를 바라보도록 입력 설정

            float waitTime = 0.2f;
            float waited = 0f;
            while (waited < waitTime && Quaternion.Angle(transform.rotation, originalRotation) > 5f)
            {
                waited += Time.deltaTime;
                creatureMover.SetInput(Vector2.zero, originalPosition + originalRotation * Vector3.forward, false, false);
                yield return null;
            }
            transform.rotation = originalRotation; // 정확히 원래 회전값으로 설정
        }


        // Legacy, CreatureMover 없이 이동
        /*
        float moveSpeed = 2.0f;
        float rotationSpeed = 360f; // 초당 회전 각도
        float stopDistance = 0.1f;  // 멈추는 거리 (오브젝트 크기에 따라 조절)

        // Y축 높이는 현재 펫의 높이 유지 (공중에 뜨거나 가라앉지 않도록)
        Vector3 targetPosXZ = new Vector3(targetPosition.x, transform.position.y, targetPosition.z);

        while (Vector3.Distance(new Vector3(transform.position.x,0,transform.position.z), new Vector3(targetPosXZ.x,0,targetPosXZ.z)) > stopDistance)
        {
            Vector3 directionToTarget = (targetPosXZ - transform.position).normalized;
            if (directionToTarget != Vector3.zero)
            {
                Quaternion targetRotation = Quaternion.LookRotation(directionToTarget);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
            }
            transform.position = Vector3.MoveTowards(transform.position, targetPosXZ, moveSpeed * Time.deltaTime);
            yield return null;
        }
        transform.position = targetPosXZ; // 정확히 목표 X, Z에 도착

        if (faceOriginalDirectionAtEnd)
        {
            while (Quaternion.Angle(transform.rotation, originalRotation) > 1f)
            {
                transform.rotation = Quaternion.RotateTowards(transform.rotation, originalRotation, rotationSpeed * Time.deltaTime);
                yield return null;
            }
            transform.rotation = originalRotation;
        }
        */

        /*
        IEnumerator SleepingRoutine()
        {
            if (creatureMover != null)
            {
                creatureMover.SetInput(Vector2.zero, transform.position + transform.forward, false, false);
            }

            Animator animator = GetComponent
            if (animator != null)
            {
                animator.SetTrigger("Sleep");
                // Animator Controller에서 "Sleep" 트리거가 설정해야 함.
            }

            yield return new WaitForSeconds(5.0f); // 잠자는 시간

            if (animator != null)
            {
                animator.SetBool("IsSleeping", false);
                // Animator Controller에서 "IsSleeping" Bool이 설정한다면 이걸로.
            }
        }
        */
    }
}