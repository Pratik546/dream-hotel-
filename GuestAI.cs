using UnityEngine;
using UnityEngine.AI;

public class GuestAI : MonoBehaviour
{
    public enum GuestState
    {
        Spawning,
        Queueing,
        WaitingReception,
        GoingToTable,
        WaitingFood,
        Eating,
        Leaving
    }

    public GuestState currentState;
    public NavMeshAgent agent;
    public Transform spawnPoint;
    public Transform[] queuePoints;
    public Transform[] tablePoints;
    public Transform exitPoint;

    public float queueWaitDuration = 2f;
    public float receptionWaitDuration = 2f;
    public float foodWaitDuration = 3f;
    public float eatingDuration = 4f;

    private float stateTimer;
    private int tableIndex;

    private void Awake()
    {
        if (agent == null)
            agent = GetComponent<NavMeshAgent>();

        if (agent == null)
            agent = gameObject.AddComponent<NavMeshAgent>();

        agent.speed = 2.2f;
        agent.angularSpeed = 360f;
        agent.acceleration = 8f;
        agent.stoppingDistance = 0.5f;
    }

    public void SetPoints(Transform spawn, Transform[] queue, Transform[] tables, Transform exit)
    {
        spawnPoint = spawn;
        queuePoints = queue;
        tablePoints = tables;
        exitPoint = exit;
        currentState = GuestState.Spawning;
        stateTimer = 0f;

        MoveToNextPoint();
    }

    private void Update()
    {
        if (agent == null)
            return;

        switch (currentState)
        {
            case GuestState.Spawning:
                if (HasReachedDestination())
                {
                    currentState = GuestState.Queueing;
                    stateTimer = 0f;
                    MoveToNextPoint();
                }
                break;
            case GuestState.Queueing:
                stateTimer += Time.deltaTime;
                if (stateTimer >= queueWaitDuration)
                {
                    currentState = GuestState.WaitingReception;
                    stateTimer = 0f;
                }
                break;
            case GuestState.WaitingReception:
                stateTimer += Time.deltaTime;
                if (stateTimer >= receptionWaitDuration)
                {
                    currentState = GuestState.GoingToTable;
                    stateTimer = 0f;
                    MoveToNextPoint();
                }
                break;
            case GuestState.GoingToTable:
                if (HasReachedDestination())
                {
                    currentState = GuestState.WaitingFood;
                    stateTimer = 0f;
                }
                break;
            case GuestState.WaitingFood:
                stateTimer += Time.deltaTime;
                if (stateTimer >= foodWaitDuration)
                {
                    currentState = GuestState.Eating;
                    stateTimer = 0f;
                }
                break;
            case GuestState.Eating:
                stateTimer += Time.deltaTime;
                if (stateTimer >= eatingDuration)
                {
                    currentState = GuestState.Leaving;
                    stateTimer = 0f;
                    MoveToNextPoint();
                }
                break;
            case GuestState.Leaving:
                if (HasReachedDestination())
                {
                    Destroy(gameObject);
                }
                break;
        }
    }

    private void MoveToNextPoint()
    {
        if (agent == null)
            return;

        switch (currentState)
        {
            case GuestState.Spawning:
                if (queuePoints != null && queuePoints.Length > 0)
                    agent.SetDestination(queuePoints[0].position);
                else if (tablePoints != null && tablePoints.Length > 0)
                    agent.SetDestination(tablePoints[0].position);
                break;
            case GuestState.GoingToTable:
                if (tablePoints != null && tablePoints.Length > 0)
                {
                    tableIndex = (tableIndex + 1) % tablePoints.Length;
                    agent.SetDestination(tablePoints[tableIndex].position);
                }
                break;
            case GuestState.Leaving:
                if (exitPoint != null)
                    agent.SetDestination(exitPoint.position);
                break;
        }
    }

    private bool HasReachedDestination()
    {
        return !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.1f;
    }
}
