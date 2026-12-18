using UnityEngine;
using System.Collections.Generic;

namespace _App.Scripts.Utils
{

    /// <summary>
    /// Utility class providing methods to draw various shapes using Gizmos
    /// </summary>
    public static class GizmoHelper
    {
        #region Public Shape Drawing Methods
        
        /// <summary>
        /// Draws an arrow pointing in the specified direction
        /// </summary>
        /// <param name="position">Origin position of the arrow</param>
        /// <param name="size">Size of the arrow</param>
        /// <param name="color">Color of the arrow</param>
        /// <param name="selectable">Make selectable</param>
        public static void DrawWireCube(Vector3 position, Vector3 size, Color? color = null, bool selectable = false)
        {
            // Save previous color to restore later
            Color prevColor = Gizmos.color;
            
            // Set color if provided
            if (color.HasValue)
                Gizmos.color = color.Value;
            
            Gizmos.DrawWireCube(position, size);
            if (selectable)
            {
                Gizmos.color = Color.clear;
                Gizmos.DrawCube(position, size);
            }
            
            // Restore previous color
            Gizmos.color = prevColor;
        }
        
        /// <summary>
        /// Draws an arrow pointing in the specified direction
        /// </summary>
        /// <param name="position">Origin position of the arrow</param>
        /// <param name="direction">Direction the arrow points to</param>
        /// <param name="size">Size of the arrow</param>
        /// <param name="color">Color of the arrow</param>
        public static void DrawArrow(Vector3 position, Vector3 direction, float size = 0.1f, Color? color = null)
        {
            Vector3[] points = GetArrowPoints(position, direction, size);
            DrawShape(points, color);
        }
        
        /// <summary>
        /// Draws a plus sign on the specified position
        /// </summary>
        /// <param name="position">Center position of the plus sign</param>
        /// <param name="size">Size of the plus sign</param>
        /// <param name="color">Color of the plus sign</param>
        public static void DrawPlus(Vector3 position, float size = 0.1f, Color? color = null)
        {
            Vector3[] points = GetPlusPoints(position, size);
            DrawShape(points, color, false); // Don't close the shape for a plus sign
        }
        
        /// <summary>
        /// Draws a minus sign on the specified position
        /// </summary>
        /// <param name="position">Center position of the minus sign</param>
        /// <param name="size">Size of the minus sign</param>
        /// <param name="color">Color of the minus sign</param>
        /// <param name="axis">Axis along which to draw the minus sign (default is X)</param>
        public static void DrawMinus(Vector3 position, float size = 0.1f, Color? color = null, Axis axis = Axis.X)
        {
            Vector3[] points = GetMinusPoints(position, size, axis);
            DrawShape(points, color, false); // Don't close the shape for a minus sign
        }

        /// <summary>
        /// Draws a square on the specified position
        /// </summary>
        /// <param name="position">Center position of the square</param>
        /// <param name="size">Size of the square</param>
        /// <param name="color">Color of the square</param>
        /// <param name="planeNormal">Normal vector of the plane on which to draw (default is world up)</param>
        public static void DrawSquare(Vector3 position, float size = 0.1f, Color? color = null, Vector3? planeNormal = null)
        {
            Vector3[] points = GetSquarePoints(position, size, planeNormal ?? Vector3.up);
            DrawShape(points, color, true); // Close the shape for a square
        }

        /// <summary>
        /// Draws a circle or arc on the specified position
        /// </summary>
        /// <param name="position">Center position of the circle</param>
        /// <param name="size">Radius of the circle</param>
        /// <param name="color">Color of the circle</param>
        /// <param name="planeNormal">Normal vector of the plane on which to draw (default is world up)</param>
        /// <param name="segments">Number of segments to use for the circle (more = smoother)</param>
        /// <param name="degrees">Arc angle in degrees (360 = full circle)</param>
        /// <param name="startAngleOffset">Starting angle offset in degrees</param>
        /// <param name="connectCenter">Whether to connect ends of the arc to the center</param>
        public static void DrawCircle(Vector3 position, float size = 0.1f, Color? color = null, Vector3? planeNormal = null, 
            int segments = 16, float degrees = 360f, float startAngleOffset = 0f, bool connectCenter = false)
        {
            Vector3[] points = GetCirclePoints(position, size, planeNormal ?? Vector3.up, segments, degrees, startAngleOffset, connectCenter);
            DrawShape(points, color, Mathf.Approximately(degrees, 360f)); // Only close the shape for a full circle
        }
        
        #endregion
        
        #region Helper Methods
        
        /// <summary>
        /// Enum defining the axis options
        /// </summary>
        public enum Axis
        {
            X,
            Y,
            Z
        }
        
        /// <summary>
        /// Draws a shape defined by an array of points using Gizmos.DrawLineStrip
        /// </summary>
        /// <param name="points">Array of points defining the shape</param>
        /// <param name="color">Color of the shape (null for default Gizmos color)</param>
        /// <param name="closed">Whether to close the shape by connecting the last point to the first</param>
        private static void DrawShape(Vector3[] points, Color? color = null, bool closed = false)
        {
            if (points == null || points.Length < 2)
                return;
                
            // Save previous color to restore later
            Color prevColor = Gizmos.color;
            
            // Set color if provided
            if (color.HasValue)
                Gizmos.color = color.Value;
            
            // Draw the line strip
            Gizmos.DrawLineStrip(points, closed);
            
            // Restore previous color
            Gizmos.color = prevColor;
        }
        
        /// <summary>
        /// Gets the points defining an arrow shape
        /// </summary>
        /// <param name="position">Origin position</param>
        /// <param name="direction">Direction vector</param>
        /// <param name="size">Size of the arrow</param>
        /// <returns>Array of points for an arrow</returns>
        private static Vector3[] GetArrowPoints(Vector3 position, Vector3 direction, float size)
        {
            direction = direction.normalized;
            
            // Calculate arrow points
            Vector3 arrowTip = position + direction * size;
            
            // For the arrowhead, we need to find perpendicular vectors to the direction
            Vector3 right = Vector3.Cross(direction, Vector3.up).normalized;
            if (right.magnitude < 0.001f)
                right = Vector3.Cross(direction, Vector3.forward).normalized;
                
            Vector3 up = Vector3.Cross(right, direction).normalized;
            
            // Create the arrowhead points
            float headSize = size * 0.3f; // Size of the arrowhead relative to total size
            
            List<Vector3> points = new List<Vector3>
            {
                position,                                    // Start point
                arrowTip,                                    // Tip of the arrow
                arrowTip - direction * headSize + right * headSize * 0.5f,  // Right side of arrowhead
                arrowTip,                                    // Back to the tip
                arrowTip - direction * headSize - right * headSize * 0.5f,  // Left side of arrowhead
                arrowTip,                                    // Back to the tip
                arrowTip - direction * headSize + up * headSize * 0.5f,     // Up side of arrowhead
                arrowTip,                                    // Back to the tip
                arrowTip - direction * headSize - up * headSize * 0.5f      // Down side of arrowhead
            };
            
            return points.ToArray();
        }
        
        /// <summary>
        /// Gets the points defining a plus sign
        /// </summary>
        /// <param name="position">Center position</param>
        /// <param name="size">Size of the plus sign</param>
        /// <returns>Array of points for a plus sign</returns>
        private static Vector3[] GetPlusPoints(Vector3 position, float size)
        {
            float halfSize = size * 0.5f;
            
            Vector3[] points = new Vector3[]
            {
                // Horizontal line
                position + new Vector3(-halfSize, 0, 0),
                position + new Vector3(halfSize, 0, 0),
                
                // Break in the line strip for vertical line
                position + new Vector3(0, -halfSize, 0),
                position + new Vector3(0, halfSize, 0)
            };
            
            return points;
        }
        
        /// <summary>
        /// Gets the points defining a minus sign
        /// </summary>
        /// <param name="position">Center position</param>
        /// <param name="size">Size of the minus sign</param>
        /// <param name="axis">Axis along which to draw the minus sign</param>
        /// <returns>Array of points for a minus sign</returns>
        private static Vector3[] GetMinusPoints(Vector3 position, float size, Axis axis)
        {
            float halfSize = size * 0.5f;
            
            Vector3[] points;
            
            switch (axis)
            {
                case Axis.X:
                    points = new Vector3[]
                    {
                        position + new Vector3(-halfSize, 0, 0),
                        position + new Vector3(halfSize, 0, 0)
                    };
                    break;
                case Axis.Y:
                    points = new Vector3[]
                    {
                        position + new Vector3(0, -halfSize, 0),
                        position + new Vector3(0, halfSize, 0)
                    };
                    break;
                case Axis.Z:
                    points = new Vector3[]
                    {
                        position + new Vector3(0, 0, -halfSize),
                        position + new Vector3(0, 0, halfSize)
                    };
                    break;
                default:
                    points = new Vector3[0];
                    break;
            }
            
            return points;
        }

        /// <summary>
        /// Gets the points defining a square
        /// </summary>
        /// <param name="position">Center position</param>
        /// <param name="size">Size of the square</param>
        /// <param name="planeNormal">Normal vector of the plane</param>
        /// <returns>Array of points for a square</returns>
        private static Vector3[] GetSquarePoints(Vector3 position, float size, Vector3 planeNormal)
        {
            float halfSize = size * 0.5f;
            
            // Find two perpendicular vectors that lie on the plane
            Vector3 right = Vector3.Cross(planeNormal, Vector3.up).normalized;
            if (right.magnitude < 0.001f)
                right = Vector3.Cross(planeNormal, Vector3.forward).normalized;
                
            Vector3 forward = Vector3.Cross(right, planeNormal).normalized;
            
            Vector3[] points = new Vector3[]
            {
                position + (-right + forward) * halfSize,   // Top-left
                position + (right + forward) * halfSize,    // Top-right
                position + (right - forward) * halfSize,    // Bottom-right
                position + (-right - forward) * halfSize    // Bottom-left
            };
            
            return points;
        }

        /// <summary>
        /// Gets the points defining a circle or arc
        /// </summary>
        /// <param name="position">Center position</param>
        /// <param name="radius">Radius of the circle</param>
        /// <param name="planeNormal">Normal vector of the plane</param>
        /// <param name="segments">Number of segments</param>
        /// <param name="degrees">Arc angle in degrees (360 = full circle)</param>
        /// <param name="startAngleOffset">Starting angle offset in degrees</param>
        /// <param name="connectCenter">Whether to connect ends of the arc to the center</param>
        /// <returns>Array of points for a circle or arc</returns>
        private static Vector3[] GetCirclePoints(Vector3 position, float radius, Vector3 planeNormal, int segments, 
                                              float degrees = 360f, float startAngleOffset = 0f, bool connectCenter = false)
        {
           // Clamp degrees and calculate actual segments needed
           degrees = Mathf.Clamp(degrees, 0.1f, 360f);
           int actualSegments = Mathf.Max(2, Mathf.CeilToInt(segments * (degrees / 360f)));
           
           // Find two perpendicular vectors that lie on the plane
           Vector3 right = Vector3.Cross(planeNormal, Vector3.up).normalized;
           if (right.magnitude < 0.001f)
               right = Vector3.Cross(planeNormal, Vector3.forward).normalized;
               
           Vector3 forward = Vector3.Cross(right, planeNormal).normalized;
           
           List<Vector3> pointsList = new List<Vector3>();
           
           // Add center point if connecting to center
           if (connectCenter)
               pointsList.Add(position);
           
           // Convert angles to radians
           float startRad = startAngleOffset * Mathf.Deg2Rad;
           float angleStep = degrees * Mathf.Deg2Rad / actualSegments;
           
           // Generate arc points
           for (int i = 0; i <= actualSegments; i++)
           {
               float angle = startRad + i * angleStep;
               float x = Mathf.Cos(angle) * radius;
               float y = Mathf.Sin(angle) * radius;
               
               pointsList.Add(position + right * x + forward * y);
           }
           
           // Connect back to center if needed
           if (connectCenter && pointsList.Count > 2)
               pointsList.Add(position);
           
           return pointsList.ToArray();
        }
        
        #endregion
    }
}