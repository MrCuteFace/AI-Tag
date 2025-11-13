using UnityEngine;
using Unity.MLAgents;
using Unity.MLAgents.Sensors;
using Unity.MLAgents.Actuators;
using System;
using Unity.Collections;

public class DirectionalAgent : Agent
{
    [Header("References")]
    public Transform opponent;           // Assign via inspector
    public float moveSpeed = 3f;
    public float rotationSpeed = 200f;
    public Vector3 currentForward;
    public Vector3 currentPosition;
    public Vector3 localPosition;
    public static Vector3 opponentSpawn;
    public static Vector3 selfSpawn;
    public static bool spawnPointsSet = false;
    float maxDistance = 12.44f;
    Vector3 opponentForward, opponentLocalPosition, opponentPosition;
    public Vector3[,] spawns = new Vector3[5, 5];
    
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
        GenerateSpawnPoints();
        lastPosition = transform.position;
    }
    
    void Update()
    {
        localPosition = transform.localPosition;
        opponentLocalPosition = opponent.GetComponent<DirectionalAgent2>().localPosition;
        currentForward = transform.forward;
        opponentForward = opponent.GetComponent<DirectionalAgent2>().currentForward;
        currentPosition = transform.position;
        opponentPosition = opponent.GetComponent<DirectionalAgent2>().currentPosition;
        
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
        // Ensure spawn points are generated before using them
        if (spawns[0, 0] == Vector3.zero)
        {
            GenerateSpawnPoints();
            Debug.Log("DirectionalAgent: Generated spawn points in OnEpisodeBegin");
        }
        
        // Reset spawn coordination flag
        spawnPointsSet = false;
        
        // Generate new spawn points for this episode
        int i1 = UnityEngine.Random.Range(0, 5);
        int j1 = UnityEngine.Random.Range(0, 5);

        int i2, j2;
        do
        {
            i2 = UnityEngine.Random.Range(0, 5);
            j2 = UnityEngine.Random.Range(0, 5);
        } while (i1 == i2 && j1 == j2);
        
        // Set spawn points
        selfSpawn = spawns[i1, j1];
        opponentSpawn = spawns[i2, j2];
        spawnPointsSet = true;
        
        Debug.Log($"DirectionalAgent: Selected spawns - Self: [{i1},{j1}] = {selfSpawn}, Opponent: [{i2},{j2}] = {opponentSpawn}");
        
        // Apply spawn to self
        transform.localPosition = selfSpawn;
        float yRotation = UnityEngine.Random.Range(0f, 360f);
        transform.rotation = Quaternion.Euler(0, yRotation, 0);
        
        // Reset tracking variables
        lastPosition = transform.position;
        timeSinceLastMove = 0f;
        consecutiveCloseFrames = 0;
        
        Debug.Log($"DirectionalAgent: Spawned at {transform.localPosition}, opponent spawn set to {opponentSpawn}");
        
        // Validate spawn positions
        if (transform.localPosition == Vector3.zero)
        {
            Debug.LogError("DirectionalAgent: Spawned at Vector3.zero! Forcing emergency position.");
            transform.localPosition = new Vector3(520f, 0.360000014f, 325f);
        }
        
        if (opponentSpawn == Vector3.zero)
        {
            Debug.LogError("DirectionalAgent: opponentSpawn is Vector3.zero! Setting emergency opponent spawn.");
            opponentSpawn = new Vector3(530f, 0.360000014f, 335f);
        }
    }
    void GenerateSpawnPoints()
    {
        float xStart = 508.55f;
        float xEnd = 530.55f;
        float zStart = 317.18f;
        float zEnd = 338.42f;

        int divisions = 5;

        float xStep = (xEnd - xStart) / (divisions - 1);
        float zStep = (zEnd - zStart) / (divisions - 1);

        for (int i = 0; i < divisions; i++)
        {
            for (int j = 0; j < divisions; j++)
            {
                float x = xStart + i * xStep;
                float z = zStart + j * zStep;
                spawns[i, j] = new Vector3(x, 0.389999986f, z);
            }
        }
        
        Debug.Log($"DirectionalAgent: Generated {divisions}x{divisions} spawn grid from ({xStart},{zStart}) to ({xEnd},{zEnd})");
        Debug.Log($"DirectionalAgent: Sample spawns - [0,0]={spawns[0,0]}, [2,2]={spawns[2,2]}, [4,4]={spawns[4,4]}");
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
                    GameManager.Instance.AddScore(1);
                    AddReward(1f);
                    
                    // End both agents' episodes
                    EndEpisode();
                    opponent.GetComponent<DirectionalAgent2>().EndEpisode();
                }
                else
                {
                    AddReward(-0.5f); // Got tagged
                    
                    // End both agents' episodes
                    EndEpisode();
                    opponent.GetComponent<DirectionalAgent2>().EndEpisode();
                }
            }
        
    }

}
