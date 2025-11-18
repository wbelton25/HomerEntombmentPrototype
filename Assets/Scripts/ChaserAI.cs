using UnityEngine;
using UnityEngine.AI;
[RequireComponent(typeof(NavMeshAgent))]
public class ChaserAI : MonoBehaviour {
    public Transform target;
    public float baseSpeed=5f;
    public float speedPerLevel=0.5f;
    public float catchDistance = 1.5f; // Distance to catch Homer
    public float pathUpdateInterval = 0.2f; // Update path 5 times per second

    private NavMeshAgent agent;
    private bool chasing;
    private float nextPathUpdate = 0f;

    void Awake(){
        agent=GetComponent<NavMeshAgent>();
        // Better NavMesh settings for chasing
        if (agent != null) {
            agent.acceleration = 12f; // Faster acceleration
            agent.angularSpeed = 360f; // Turn faster
            agent.stoppingDistance = 0.5f; // Get closer to target
            agent.radius = 0.5f; // Smaller radius for better navigation
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.HighQualityObstacleAvoidance;
        }
    }

    void Update(){
        if(chasing && target && agent != null && agent.enabled && agent.isOnNavMesh) {
            // Update path periodically instead of every frame for better performance
            if (Time.time >= nextPathUpdate) {
                agent.SetDestination(target.position);
                nextPathUpdate = Time.time + pathUpdateInterval;

                // Debug every path update
                float dist = Vector3.Distance(transform.position, target.position);
                Debug.Log($"Bart chasing: Pos={transform.position}, Target={target.position}, Dist={dist:F1}, Speed={agent.speed}, HasPath={agent.hasPath}, PathPending={agent.pathPending}, PathStatus={agent.pathStatus}");

                // Check if path is invalid
                if (agent.pathStatus == NavMeshPathStatus.PathInvalid) {
                    Debug.LogError("❌ Bart's path is INVALID! Target or Bart may be off NavMesh!");
                } else if (agent.pathStatus == NavMeshPathStatus.PathPartial) {
                    Debug.LogWarning("⚠️ Bart has PARTIAL path - NavMesh may have holes!");
                }
            }

            // Check if close enough to catch Homer
            float distToTarget = Vector3.Distance(transform.position, target.position);
            if (distToTarget <= catchDistance) {
                CatchPlayer();
            }
        } else if (chasing) {
            // Debug why Bart isn't chasing
            Debug.LogWarning($"Bart not moving! Target={target!=null}, Agent={agent!=null}, Enabled={agent?.enabled}, OnNavMesh={agent?.isOnNavMesh}");
        }
    }

    void CatchPlayer() {
        if (chasing) { // Only catch once
            chasing = false;
            Debug.Log("Bart caught Homer!");
            FindFirstObjectByType<GameManager>()?.PlayerCaught();
        }
    }

    public void SetDifficulty(int level){
        agent.speed=baseSpeed+(level-1)*speedPerLevel;
        Debug.Log($"Bart speed set to: {agent.speed} for level {level}");
    }

    public void StartChasing(){
        chasing=true;
        Debug.Log("Bart started chasing!");
    }

    // Keep collision as backup
    void OnCollisionEnter(Collision c){
        if(c.transform==target) CatchPlayer();
    }

    // Also detect trigger collisions
    void OnTriggerEnter(Collider other){
        if(other.transform==target) CatchPlayer();
    }
}
