using UnityEngine;
using System.Collections;

public class SkeletonPatrolRoute : MonoBehaviour
{
    [Header("Patrol Settings")]
    public Transform[] patrolPoints; // Array of patrol points
    public bool loopPatrol = true;   // Should the patrol loop back to start?
    
    [Header("Visual Settings")]
    public Color pathColor = Color.cyan;
    public Color pointColor = Color.yellow;
    public float pointSize = 0.5f;
    
    private void OnDrawGizmos()
    {
        if (patrolPoints == null || patrolPoints.Length < 2)
            return;
            
        // Draw lines between patrol points
        Gizmos.color = pathColor;
        
        for (int i = 0; i < patrolPoints.Length - 1; i++)
        {
            if (patrolPoints[i] != null && patrolPoints[i+1] != null)
                Gizmos.DrawLine(patrolPoints[i].position, patrolPoints[i+1].position);
        }
        
        // Draw line between last and first point if looping
        if (loopPatrol && patrolPoints.Length > 2 && 
            patrolPoints[0] != null && patrolPoints[patrolPoints.Length-1] != null)
        {
            Gizmos.DrawLine(patrolPoints[patrolPoints.Length-1].position, patrolPoints[0].position);
        }
        
        // Draw spheres at each patrol point
        Gizmos.color = pointColor;
        foreach (var point in patrolPoints)
        {
            if (point != null)
                Gizmos.DrawSphere(point.position, pointSize);
        }
    }
    
    // Helper method to create patrol points
    public void CreatePatrolPoints(int count)
    {
        patrolPoints = new Transform[count];
        for (int i = 0; i < count; i++)
        {
            GameObject point = new GameObject("PatrolPoint_" + i);
            point.transform.SetParent(this.transform);
            point.transform.position = transform.position + new Vector3(Random.Range(-5f, 5f), 0, Random.Range(-5f, 5f));
            patrolPoints[i] = point.transform;
        }
    }
    
    // Provide an easy way to set up patrol points in a circle
    public void CreateCircularPatrol(float radius, int pointCount)
    {
        patrolPoints = new Transform[pointCount];
        
        for (int i = 0; i < pointCount; i++)
        {
            float angle = i * (360f / pointCount);
            float radian = angle * Mathf.Deg2Rad;
            
            Vector3 position = transform.position + new Vector3(
                Mathf.Cos(radian) * radius,
                0f,
                Mathf.Sin(radian) * radius
            );
            
            GameObject point = new GameObject("PatrolPoint_" + i);
            point.transform.SetParent(this.transform);
            point.transform.position = position;
            patrolPoints[i] = point.transform;
        }
    }
    
    // Set up patrol route in a grid pattern
    public void CreateGridPatrol(int rows, int cols, float spacing)
    {
        patrolPoints = new Transform[rows * cols];
        
        int index = 0;
        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < cols; c++)
            {
                Vector3 position = transform.position + new Vector3(
                    c * spacing, 
                    0f, 
                    r * spacing
                );
                
                GameObject point = new GameObject("PatrolPoint_" + index);
                point.transform.SetParent(this.transform);
                point.transform.position = position;
                patrolPoints[index] = point.transform;
                index++;
            }
        }
    }
}