using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Playables;
using UnityEngine.UI;


public static class PaintCalUtil
{
    public static Func<float, float> BuildPointConstraintMathFun(Vector2 p0, Vector2 p1, Vector2 p2)
    {
        //  x0², x0, 1, 0
        //  x1², x1, 1, 0
        //  x2², x2, 1, 0
        //    0,  0, 0, 1
        Matrix4x4 A = new Matrix4x4();
        A.SetRow(0, new Vector4(Mathf.Pow(p0.x, 2), p0.x, 1, 0));
        A.SetRow(1, new Vector4(Mathf.Pow(p1.x, 2), p1.x, 1, 0));
        A.SetRow(2, new Vector4(Mathf.Pow(p2.x, 2), p2.x, 1, 0));
        A.SetRow(3, new Vector4(0, 0, 0, 1));

        // [y0, y1, y2, 0]
        Vector4 b = new Vector4(p0.y, p1.y, p2.y, 0);

        // [a2, a1, a0, 0]
        Vector4 coeffs = A.inverse * b;
        float a2 = coeffs.x;
        float a1 = coeffs.y;
        float a0 = coeffs.z;

        return x => a2 * Mathf.Pow(x, 2) + a1 * x + a0;
    }

    public static Func<float, float> BuildMixConstraintMathFun(Vector2 p0, Vector2 p0_div1, Vector2 p1, Vector2 p1_div1)
    {
        float x0 = p0.x;
        float x1 = p1.x;
        // f(x0)     x0³  , x0²  , x0 , 1
        // f'(x0)    3x0² , 2x0  , 1  , 0
        // f(x1)     x1³  , x1²  , x1 , 1
        // f'(x1)    3x1² , 2x1  , 1  , 0
        Matrix4x4 A = new Matrix4x4();
        A.SetRow(0, new Vector4(Mathf.Pow(x0, 3), Mathf.Pow(x0, 2), x0, 1));
        A.SetRow(1, new Vector4(3 * Mathf.Pow(x0, 2), 2 * x0, 1, 0));
        A.SetRow(2, new Vector4(Mathf.Pow(x1, 3), Mathf.Pow(x1, 2), x1, 1));
        A.SetRow(3, new Vector4(3 * Mathf.Pow(x1, 2), 2 * x1, 1, 0));

        //  b [y0, y0', y1, y1']
        Vector4 b = new Vector4(p0.y, p0_div1.y, p1.y, p1_div1.y);

        //  [a3,a2,a1,a0]
        Vector4 coeffs = A.inverse * b;
        float a3 = coeffs.x;
        float a2 = coeffs.y;
        float a1 = coeffs.z;
        float a0 = coeffs.w;

        return x => a3 * Mathf.Pow(x, 3) + a2 * Mathf.Pow(x, 2) + a1 * x + a0;
    }

    public static Func<float, Vector2> BuildVectorValueFun(Func<float, float> xFun, Func<float, float> yFun)
    {
        return t =>
        {
            float x = xFun(t);
            float y = yFun(t);
            return new Vector2(x, y);
        };
    }
     
}
