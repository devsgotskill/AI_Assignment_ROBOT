using System;
using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;
public class EnemyBehavior : MonoBehaviour
{
    private List<Vector2Int> openSet = new List<Vector2Int>();
    private HashSet<Vector2Int> closedSet = new HashSet<Vector2Int>();
    private Dictionary<Vector2Int, Vector2Int> cameFrom = new Dictionary<Vector2Int, Vector2Int>();
    private Dictionary<Vector2Int, float> gScore = new Dictionary<Vector2Int, float>();
    private Dictionary<Vector2Int, float> fScore = new Dictionary<Vector2Int, float>();

    private void Awake()
    {
        // controller has the animations + moving + shooting
        controller = GetComponent<EnemyController>();
    }
    EnemyController controller;
    private Transform player;

    private void Start()
    {
        controller.InitializeController();

        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");

        if (playerObject == null)
        {
            Debug.LogError("Could not find Player!", this);
            return;
        }

        player = playerObject.transform;

        List<Vector2Int> path = GetPathToPlayer();
        
        if (path.Count > 0)
        {
            controller.SetMoveBuffer(path);
        }
    }
    private void Update()
    {
        if (player == null) return;

        // This is required to update the controller that moves the enemy and makes it shoot.
        controller.UpdateController();

        //MoveNorth();

        // Maybe update your statemachine here? ;)
        if (controller.moveBuffer.Count == 0)
        {
            Vector2Int myPosition = controller.GetPosition(transform.position);
            Vector2Int playerPosition = controller.GetPosition(player.position);

            float distance = Vector2.Distance(myPosition, playerPosition);

            if (distance >= 2f && distance <= 3f)
            {
                if (controller.shootBuffer.Count == 0)
                {
                    controller.AddShootBuffer(player.position);
                }
            }
            else
            {
                List<Vector2Int> path = GetPathToPlayer();

                if (path.Count > 0)
                {
                    controller.SetMoveBuffer(path);
                }
            }
        }
    }

    public void MoveNorth() // The most basic way to move the controller (used only for testing)
    {
        Vector2Int myCurrent = controller.GetPosition(transform.position);
        Vector2Int moveForward = myCurrent += new Vector2Int(0, 1);
        if (controller.CanStep(myCurrent, moveForward)) controller.AppendMoveBuffer(moveForward);
    }

    public List<Vector2Int> GetPath(Vector3 aGoal)
    {
        List<Vector2Int> path = new List<Vector2Int>();

        // In the beginning for your djikstra you might want a start and goal position in gridspace!
        // GetPosition will return a world pos converted to gridspace
        // (it will always return the closest tile to the position you gave)

        Vector2Int start = controller.GetPosition(transform.position);


        Vector2Int goal = controller.GetPosition(aGoal);


        // you can check if a point is even walkable
        if (!controller.IsWalkable(start) || !controller.IsWalkable(goal))
        {
            return path;
        }

        // you can get the 8 neighbors of a tile
        List<Vector2Int> neighbors = controller.GetNeighbors(start);

        // This current acts as a marker for where i currently am in the algorithm
        Vector2Int current = start;

        for (int i = 0; i < neighbors.Count; i++)
        {
            // can step will see if you can actually walk to this tile FROM x to y
            // if the tile you want to walk to is too far away it won't work
            // CanStep will also do a IsWalkable check for you.
            if (controller.CanStep(current, neighbors[i]))
            {
                current = neighbors[i];
                path.Add(current);
            }
        }

        // The following code is just filling the path with more tiles going positive in x.
        // if at any point i reach a tile that i can't step on, i break the for loop.
        for (int i = 0; i < 100; i++)
        {
            if (controller.CanStep(current, current + new Vector2Int(1, 0)))
            {
                current = current + new Vector2Int(1, 0);
                path.Add(current);
            }
            else
            {
                break;
            }
        }

        // You can also try to shoot at a position! like the player >:)
        // Adding multiple at the same time means that the enemy will
        // stop moving and shoot until it's shoot buffer is empty

        // Remember! The shoot buffer is not part of the grid positions,
        // It only lives in world position.
        controller.AddShootBuffer(transform.position + new Vector3(10, 0, 0));
        controller.AddShootBuffer(transform.position + new Vector3(-10, 0, 0));
        controller.AddShootBuffer(transform.position + new Vector3(0, 0, 10));
        controller.AddShootBuffer(transform.position + new Vector3(0, 0, -10));

        return path;
    }
    private List<Vector2Int> FindAStarPath(Vector2Int start, Vector2Int goal)
    {
        openSet.Clear();
        closedSet.Clear();
        cameFrom.Clear();
        gScore.Clear();
        fScore.Clear();

        openSet.Add(start);

        gScore[start] = 0;
        fScore[start] = Vector2.Distance(start, goal);

        while (openSet.Count > 0)
        {
            Vector2Int current = openSet[0];
            float lowestScore = fScore[current];

            foreach (Vector2Int tile in openSet)
            {
                if (fScore[tile] < lowestScore)
                {
                    current = tile;
                    lowestScore = fScore[tile];
                }
            }

            if (current == goal)
            {
                return ReconstructPath(current, start);
            }

            openSet.Remove(current);
            closedSet.Add(current);

            List<Vector2Int> neighbors = controller.GetNeighbors(current);

            foreach (Vector2Int neighbor in neighbors)
            {
                if (closedSet.Contains(neighbor))
                    continue;

                if (!controller.CanStep(current, neighbor))
                    continue;

                float tentativeGScore = gScore[current] + Vector2.Distance(current, neighbor);

                if (!gScore.ContainsKey(neighbor) || tentativeGScore < gScore[neighbor])
                {
                    cameFrom[neighbor] = current;
                    gScore[neighbor] = tentativeGScore;
                    fScore[neighbor] = tentativeGScore + Vector2.Distance(neighbor, goal);

                    if (!openSet.Contains(neighbor))
                        openSet.Add(neighbor);
                }
            }
        }

        return new List<Vector2Int>();
    }
    private List<Vector2Int> ReconstructPath(Vector2Int current, Vector2Int start)
    {
        List<Vector2Int> path = new List<Vector2Int>();

        while (current != start)
        {
            path.Add(current);
            current = cameFrom[current];
        }

        path.Reverse();

        return path;
    }
    private List<Vector2Int> GetPathToPlayer()
    {
        if (controller == null)
        {
            Debug.LogError("EnemyBehavior: EnemyController is missing!", this);
            return new List<Vector2Int>();
        }
        if (player == null)
        {
            Debug.LogError("EnemyBehavior: Player reference is missing!", this);
            return new List<Vector2Int>();
        }

        Vector2Int start = controller.GetPosition(transform.position);
        Vector2Int playerPosition = controller.GetPosition(player.position);

        List<Vector2Int> bestPath = new List<Vector2Int>();
        float bestCost = float.MaxValue;

        if (!controller.IsWalkable(start))
            return bestPath;

        for (int x = -3; x <= 3; x++)
        {
            for (int y = -3; y <= 3; y++)
            {
                Vector2Int goal = playerPosition + new Vector2Int(x, y);

                float distance = Vector2.Distance(goal, playerPosition);

                if (distance < 2f || distance > 3f)
                    continue;

                if (!controller.IsWalkable(goal))
                    continue;

                List<Vector2Int> path = FindAStarPath(start, goal);

                if (path.Count == 0)
                    continue;

                float cost = 0f;
                Vector2Int previous = start;

                foreach (Vector2Int tile in path)
                {
                    cost += Vector2.Distance(previous, tile);
                    previous = tile;
                }

                if (cost < bestCost)
                {
                    bestCost = cost;
                    bestPath = path;
                }
            }
        }

        return bestPath;
    }
}
