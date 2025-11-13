using UnityEngine;
using Unity.MLAgents;
using Unity.MLAgents.Sensors;
using Unity.MLAgents.Actuators;
using System;

public class DirectionalAgent2 : Agent
{
    [Header("References")]
    public Transform opponent;           // Assign via inspector
    public float moveSpeed = 3f;
    public float rotationSpeed = 200f;
    public Vector3 currentForward;
    public Vector3 currentPosition;
    public Vector3 localPosition;
    float maxDistance = 12.44f;
    Vector3 opponentForward, opponentLocalPosition, opponentPosition;
    
    // Anti-repetitive behavior tracking
    private Vector3 lastPosition;
    private float timeSinceLastMove = 0f;
    private int consecutiveCloseFrames = 0;

    void Start()
    {
        foreach (var agent in GameObject.FindGameObjectsWithTag("Player"))
        {
            if (agent != this.gameObject)
            {
                opponent = agent.transform;
            }
        }
        lastPosition = transform.position;
    }
    
    void Update()
    {
        localPosition = transform.localPosition;
        opponentLocalPosition = opponent.GetComponent<DirectionalAgent>().localPosition;
        currentForward = transform.forward;
        opponentForward = opponent.GetComponent<DirectionalAgent>().currentForward;
        currentPosition = transform.position;
        opponentPosition = opponent.GetComponent<DirectionalAgent>().currentPosition;

        // Track movement for anti-repetitive rewards
        float distanceMoved = Vector3.Distance(transform.position, lastPosition);
        if (distanceMoved < 0.1f)
        {
            timeSinceLastMove += Time.deltaTime;
        }
        else
        {
            timeSinceLastMove = 0f;
            lastPosition = transform.position;
        }
    }
    
    private void FixedUpdate() {
        float distance = Vector3.Distance(transform.position, opponent.position);
        
        // Modified proximity reward to prevent camping
        if (distance > 1f) // Only reward when not too close
        {
            float proximityReward = Mathf.Clamp01(1f - distance / maxDistance) * 0.005f; // Reduced reward
            AddReward(proximityReward);
        }
        else
        {
            consecutiveCloseFrames++;
            // Penalize staying too close for too long
            if (consecutiveCloseFrames > 50) // About 1 second at 50 FPS
            {
                AddReward(-0.001f);
            }
        }
        
        if (distance > 2f)
        {
            consecutiveCloseFrames = 0;
        }
        
        // Penalize not moving
        if (timeSinceLastMove > 2f)
        {
            AddReward(-0.005f);
        }
    }
    
    public override void OnEpisodeBegin()
    {
        // Direct spawn coordination - no coroutine needed
        SetSpawnPosition();
    }
    
    private void SetSpawnPosition()
    {
        // Try multiple approaches to get a valid spawn position
        Vector3 spawnPos = Vector3.zero;
        bool spawnSet = false;
        
        // First attempt: Use coordinated spawn
        if (DirectionalAgent.spawnPointsSet && DirectionalAgent.opponentSpawn != Vector3.zero)
        {
            spawnPos = DirectionalAgent.opponentSpawn;
            spawnSet = true;
            Debug.Log($"DirectionalAgent2: Using coordinated spawn at {spawnPos}");
        }
        
        // Second attempt: Generate own spawn from grid
        if (!spawnSet)
        {
            DirectionalAgent dirAgent = opponent?.GetComponent<DirectionalAgent>();
            if (dirAgent != null && dirAgent.spawns != null && dirAgent.spawns[0, 0] != Vector3.zero)
            {
                // Find a spawn point that's not the same as the opponent's
                Vector3 opponentPos = dirAgent.transform.localPosition;
                int attempts = 0;
                do
                {
                    int i = UnityEngine.Random.Range(0, 5);
                    int j = UnityEngine.Random.Range(0, 5);
                    spawnPos = dirAgent.spawns[i, j];
                    attempts++;
                } while (Vector3.Distance(spawnPos, opponentPos) < 2f && attempts < 10);
                
                spawnSet = true;
                Debug.Log($"DirectionalAgent2: Using grid spawn at {spawnPos} (distance from opponent: {Vector3.Distance(spawnPos, opponentPos)})");
            }
            else
            {
                Debug.LogWarning("DirectionalAgent2: Could not access opponent's spawn grid");
            }
        }
        
        // Final fallback: Safe position
        if (!spawnSet || spawnPos == Vector3.zero)
        {
            spawnPos = new Vector3(525f, 0.360000014f, 330f);
            Debug.Log("DirectionalAgent2: Using emergency fallback spawn");
        }
        
        // Apply the spawn position
        transform.localPosition = spawnPos;
        float yRotation = UnityEngine.Random.Range(0f, 360f);
        transform.rotation = Quaternion.Euler(0, yRotation, 0);
        
        // Reset tracking variables
        lastPosition = transform.position;
        timeSinceLastMove = 0f;
        consecutiveCloseFrames = 0;
        
        Debug.Log($"DirectionalAgent2: Final spawn at {transform.localPosition} with rotation {yRotation}");
        
        // Validate spawn position is not zero
        if (transform.localPosition == Vector3.zero)
        {
            Debug.LogError("DirectionalAgent2: Spawned at Vector3.zero! Forcing emergency position.");
            transform.localPosition = new Vector3(525f, 0.360000014f, 330f);
        }
    }

    public override void CollectObservations(VectorSensor sensor)
    {
        // Self position (3)
        sensor.AddObservation(localPosition);

        // Self forward direction (3)
        sensor.AddObservation(currentForward);

        // Opponent position (3)
        sensor.AddObservation(opponentLocalPosition);

        // Opponent forward direction (3)
        sensor.AddObservation(opponentForward);

        // Relative direction to opponent (3)
        Vector3 toOpponent = opponentPosition - currentPosition;
        sensor.AddObservation(toOpponent.normalized);

        // Distance to opponent (1)
        sensor.AddObservation(toOpponent.magnitude);

        // Optional: who is facing whom more (1)
        float dotSelf = Vector3.Dot(currentForward, toOpponent.normalized);
        float dotOther = Vector3.Dot(opponentForward, -toOpponent.normalized);
        sensor.AddObservation(dotSelf - dotOther);
    }

    public override void OnActionReceived(ActionBuffers actions)
    {
        float move = actions.ContinuousActions[0];  // Forward/backward
        float rotate = actions.ContinuousActions[1];  // Turn left/right
        
        // Move forward
        transform.position += transform.forward * move * moveSpeed * Time.deltaTime;

        // Rotate around Y axis
        transform.Rotate(Vector3.up * rotate * rotationSpeed * Time.deltaTime);

        // Reduced time penalty to encourage exploration
        AddReward(-0.005f);
        
        // Reward for taking actions (prevents standing still)
        float actionMagnitude = Mathf.Abs(move) + Mathf.Abs(rotate);
        AddReward(actionMagnitude * 0.001f);
    }

    public override void Heuristic(in ActionBuffers actionsOut)
    {
        var cont = actionsOut.ContinuousActions;
        cont[0] = Input.GetAxis("Vertical");     // W/S or Up/Down
        cont[1] = Input.GetAxis("Horizontal");   // A/D or Left/Right
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.transform == opponent)
        { 
            Debug.Log($"{gameObject.name} forward: {transform.forward}, opponent: {opponent.name}, opponent forward: {opponentForward}");
            float dotSelf = Vector3.Dot(currentForward, (opponentPosition - currentPosition).normalized);
            float dotOther = Vector3.Dot(opponentForward, (currentPosition - opponentPosition).normalized);
            
            if (dotSelf > dotOther)
            {
                GameManager.Instance.AddScore(2);
                AddReward(1f);
                
                // End both agents' episodes
                EndEpisode();
                opponent.GetComponent<DirectionalAgent>().EndEpisode();
            }
            else
            {
                AddReward(-0.5f); // Got tagged
                
                // End both agents' episodes
                EndEpisode();
                opponent.GetComponent<DirectionalAgent>().EndEpisode();
            }
        }
    }

}
