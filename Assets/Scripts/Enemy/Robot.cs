using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent), typeof(EnemyHealth))]
public class Robot : MonoBehaviour
{
    [SerializeField] private Transform playerTarget;

    private const float MinLinkDuration = 0.35f;
    private float linkProgress;

    private enum LinkPhase
    {
        Inactive,
        FacePlayer,
        FaceExit,
        Crossing
    }

    private const float LinkTurnSpeed = 540f;
    [SerializeField, Min(0.05f)]
    private float jumpClearance = 0.55f;
    private const float JumpGravity = 32f;

    private LinkPhase linkPhase;
    private bool previousUpdateRotation;
    private Vector3 playerAtEntry;
    private Vector3 linkEnd;
    private float linkDuration;
    private float launchSpeed;

    private Vector3 linkStart;

    private NavMeshAgent agent;
    private EnemyHealth enemyHealth;


    private void Awake()
    {
        if (!TryGetComponent(out agent) || !TryGetComponent(out enemyHealth))
        {
            Debug.LogError("Robot requires NavMeshAgent and EnemyHealth.", this);
            enabled = false;
            return;
        }

        agent.autoTraverseOffMeshLink = false;
    }
    public void Initialize(Transform target)
    {
        playerTarget = target;
    }

    private void Start()
    {
        if (playerTarget == null)
        {
            Debug.LogError("Robot has no player target assigned.", this);
            enabled = false;
        }
    }
    private void Update()
    {
        if (agent == null || !agent.isActiveAndEnabled) return;

        if (agent.isOnOffMeshLink)
        {
            TraverseLink();
            return;
        }

        linkProgress = 0f;

        if (playerTarget != null && agent.isOnNavMesh)
            agent.SetDestination(playerTarget.position);
    }

    private void TraverseLink()
    {
        if (linkPhase == LinkPhase.Inactive)
            BeginLink();

        if (linkPhase == LinkPhase.FacePlayer)
        {
            if (FacePoint(playerAtEntry))
                linkPhase = LinkPhase.FaceExit;

            return;
        }

        if (linkPhase == LinkPhase.FaceExit)
        {
            if (!FacePoint(linkEnd)) return;

            linkPhase = LinkPhase.Crossing;
        }

        linkProgress = Mathf.Clamp01(linkProgress + Time.deltaTime / linkDuration);

        Vector3 position = Vector3.Lerp(linkStart, linkEnd, linkProgress);

        if (launchSpeed > 0f && linkProgress < 1f)
        {
            float t = linkProgress * linkDuration;

            position.y = linkStart.y + launchSpeed * t - 0.5f * JumpGravity * t * t;

        }

        transform.position = position;

        if (linkProgress < 1f) return;

        agent.CompleteOffMeshLink();
        ResetLink();
    }

    private void BeginLink()
    {
        var data = agent.currentOffMeshLinkData;

        linkStart = transform.position;
        linkEnd = data.endPos + Vector3.up * agent.baseOffset;

        previousUpdateRotation = agent.updateRotation;
        agent.updateRotation = false;

        linkProgress = 0f;
        linkPhase = LinkPhase.FaceExit;

        bool jump = data.owner is Unity.AI.Navigation.NavMeshLink link
            ? link.area == NavMesh.GetAreaFromName("Jump")
            : Mathf.Abs(linkEnd.y - linkStart.y) > 0.15f;

        if (jump)
        {
            float peak = Mathf.Max(linkStart.y, linkEnd.y) + jumpClearance;
            launchSpeed = Mathf.Sqrt(2f * JumpGravity * (peak - linkStart.y));
            float fallTime = Mathf.Sqrt(2f * (peak - linkEnd.y) / JumpGravity);
            linkDuration = launchSpeed / JumpGravity + fallTime;

            return;
        }

        launchSpeed = 0f;

        linkDuration = Mathf.Max(MinLinkDuration, Vector3.Distance(linkStart, linkEnd) / agent.speed);

        if (playerTarget != null)
        {
            playerAtEntry = playerTarget.position;
            linkPhase = LinkPhase.FacePlayer;
        }
    }

    private bool FacePoint(Vector3 point)
    {
        Vector3 direction = point - linkStart;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.0001f)
            return true;

        Quaternion target = Quaternion.LookRotation(direction);

        transform.rotation = Quaternion.RotateTowards(transform.rotation, target, LinkTurnSpeed * Time.deltaTime);

        return Quaternion.Angle(transform.rotation, target) < 0.5f;
    }

    private void ResetLink()
    {
        if (linkPhase == LinkPhase.Inactive) return;

        if (agent != null)
            agent.updateRotation = previousUpdateRotation;

        linkPhase = LinkPhase.Inactive;
    }

    private void OnDisable()
    {
        ResetLink();
    }
    private void OnTriggerEnter(Collider other)
    {
        if (!isActiveAndEnabled || enemyHealth == null) return;

        if (other.CompareTag("Player"))
        {
            enemyHealth.SelfDestruct();
        }
    }
}
