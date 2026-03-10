//-----------------------------------------------------------------------
// <copyright file="PaintView.cs" company="Codingworks Game Development">
//     Copyright (c) codingworks. All rights reserved.
// </copyright>
// <author> codingworks </author>
// <email> coding2233@163.com </email>
// <time> 2017-12-10 </time>
//-----------------------------------------------------------------------

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Playables;
using UnityEngine.UI;


public class PaintView : MonoBehaviour
{
    struct LastPoint
    {
        public float time;
        public Vector2 pos;
    }

    public enum LerpTyep
    {
        liner, Lagrange3Point, Hermite2Point, mix
    }

    #region 属性

    //绘图shader&material
    [SerializeField]
    private Shader _paintBrushShader;
    private Material _paintBrushMat;
    //清理renderTexture的shader&material
    [SerializeField]
    private Shader _clearBrushShader;
    private Material _clearBrushMat;
    //默认笔刷RawImage
    [SerializeField]
    private RawImage _defaultBrushRawImage;
    //默认笔刷&笔刷合集
    [SerializeField]
    private Texture _defaultBrushTex;
    //renderTexture
    private RenderTexture _renderTex;
    //默认笔刷RawImage
    [SerializeField]
    private Image _defaultColorImage;
    //绘画的画布
    [SerializeField]
    private RawImage _paintCanvas;
    //笔刷的默认颜色&颜色合集
    [SerializeField]
    private Color _defaultColor;
    //笔刷大小的slider
    private Text _brushSizeText;
    //笔刷的大小
    private float _brushSize;
    //屏幕的宽高
    private int _screenWidth;
    private int _screenHeight;
    //笔刷的间隔大小
    private float _brushLerpSize;


    //默认上一次点的位置
    private List<LastPoint> _cachePointList = new();
    private List<LastPoint> _abortPointList = new();

    public LerpTyep lerpType = LerpTyep.liner;

    public bool enAbleDebugColor = false;
    #endregion


    void Start()
    {
        Application.targetFrameRate = 30;
        InitData();
    }

    private void Update()
    {
        Color clearColor = new Color(0, 0, 0, 0);
        if (Input.GetKeyDown(KeyCode.Space))
        {
            Graphics.Blit(null, _renderTex, _clearBrushMat);
        }
    }


    #region 外部接口

    public void SetBrushSize(float size)
    {
        _brushSize = size;
        _paintBrushMat.SetFloat("_Size", _brushSize);
    }

    public void SetBrushTexture(Texture texture)
    {
        _defaultBrushTex = texture;
        _paintBrushMat.SetTexture("_BrushTex", _defaultBrushTex);
        _defaultBrushRawImage.texture = _defaultBrushTex;
    }

    public void SetBrushColor(Color color)
    {
        _defaultColor = color;
        _paintBrushMat.SetColor("_Color", _defaultColor);
        _defaultColorImage.color = _defaultColor;
    }
    /// <summary>
    /// 选择颜色
    /// </summary>
    /// <param name="image"></param>
    public void SelectColor(Image image)
    {
        SetBrushColor(image.color);
    }
    /// <summary>
    /// 选择笔刷
    /// </summary>
    /// <param name="rawImage"></param>
    public void SelectBrush(RawImage rawImage)
    {
        SetBrushTexture(rawImage.texture);
    }
    /// <summary>
    /// 设置笔刷大小
    /// </summary>
    /// <param name="value"></param>
    public void BrushSizeChanged(Slider slider)
    {
        //  float value = slider.maxValue + slider.minValue - slider.value;
        SetBrushSize(Remap(slider.value, 300.0f, 30.0f));
        if (_brushSizeText == null)
        {
            _brushSizeText = slider.transform.Find("Background/Text").GetComponent<Text>();
        }
        _brushSizeText.text = slider.value.ToString("f2");
    }

    /// <summary>
    /// 拖拽
    /// </summary>
    public void DragUpdate()
    {
        if (_renderTex && _paintBrushMat)
        {
            if (Input.GetMouseButton(0))
                addPointAndPaint(Input.mousePosition);
        }
    }
    /// <summary>
    /// 拖拽结束
    /// </summary>
    public void DragEnd()
    {
        _cachePointList.Clear();
        _abortPointList.Clear();
    }

    #endregion

    #region 内部函数

    //初始化数据
    void InitData()
    {
        _brushSize = 300.0f;
        _brushLerpSize = (_defaultBrushTex.width + _defaultBrushTex.height) / 2.0f / _brushSize;
        _cachePointList.Clear();

        if (_paintBrushMat == null)
        {
            UpdateBrushMaterial();
        }
        if (_clearBrushMat == null)
            _clearBrushMat = new Material(_clearBrushShader);
        if (_renderTex == null)
        {
            _screenWidth = Screen.width;
            _screenHeight = Screen.height;
            _renderTex = RenderTexture.GetTemporary(_screenWidth, _screenHeight, 24);
            _paintCanvas.texture = _renderTex;
        }
        Graphics.Blit(null, _renderTex, _clearBrushMat);
    }

    //更新笔刷材质
    private void UpdateBrushMaterial()
    {
        _paintBrushMat = new Material(_paintBrushShader);
        _paintBrushMat.SetTexture("_BrushTex", _defaultBrushTex);
        _paintBrushMat.SetColor("_Color", _defaultColor);
        _paintBrushMat.SetFloat("_Size", _brushSize);
    }





    private void Paint(Vector2 point)
    {
        if (point.x < 0 || point.x > _screenWidth || point.y < 0 || point.y > _screenHeight)
            return;

        Vector2 uv = new Vector2(point.x / (float)_screenWidth,
            point.y / (float)_screenHeight);
        _paintBrushMat.SetVector("_UV", uv);
        Graphics.Blit(_renderTex, _renderTex, _paintBrushMat);
    }
    /// <summary>
    /// 重映射  默认  value 为1-100
    /// </summary>
    /// <param name="value"></param>
    /// <param name="maxValue"></param>
    /// <param name="minValue"></param>
    /// <returns></returns>
    private float Remap(float value, float startValue, float enValue)
    {
        float returnValue = (value - 1.0f) / (100.0f - 1.0f);
        returnValue = (enValue - startValue) * returnValue + startValue;
        return returnValue;
    }

    #endregion


    private void addPointAndPaint(Vector2 point)
    {
        _cachePointList.Add(new LastPoint
        {
            pos = point,
            time = Time.time
        });


        Func<float, Vector2> finalLerpFunction = null;
        if (_cachePointList.Count < 2) return;

        var p0 = _cachePointList[0].pos;
        var p1 = _cachePointList[1].pos;

        if (lerpType == LerpTyep.liner)
        {
            finalLerpFunction = BuildLinerLerpFun(p0, p1);
            DrawAndPointListUpdate(finalLerpFunction, p0, p1);
            return;
        }


        Color? debugColor = _defaultColor ;
        if (_cachePointList.Count < 3) return;

        var p2 = _cachePointList[2].pos;
        var dt0 = Vector2.Distance(p0, p1);
        var dt1 = Vector2.Distance(p2, p1);
        var p0t = 0f;
        var p1t = dt0;
        var p2t = dt0 + dt1;

        var p0X = new Vector2(p0t, p0.x);
        var p1X = new Vector2(p1t, p1.x);
        var p2X = new Vector2(p2t, p2.x);

        var p0Y = new Vector2(p0t, p0.y);
        var p1Y = new Vector2(p1t, p1.y);
        var p2Y = new Vector2(p2t, p2.y);


        Vector2 p0X_div1, p0Y_div1;
        if (_abortPointList.Count > 0)
        {
            var p_0_1 = _abortPointList[0].pos; // 0-1的意思
            var dtCenter = Vector2.Distance(p_0_1, p1);
            p0X_div1 = new Vector2(p0t, (p1.x - p_0_1.x) / dtCenter);  // 中心差分
            p0Y_div1 = new Vector2(p0t, (p1.y - p_0_1.y) / dtCenter);  // 中心差分
        }
        else
        {
            p0X_div1 = new Vector2(p0t, (p1.x - p0.x) / dt0);
            p0Y_div1 = new Vector2(p0t, (p1.y - p0.y) / dt0);
        }

        var p1X_div1 = new Vector2(p1t, (p2.x - p0.x) / (dt1 + dt0));  // 中心差分
        var p1Y_div1 = new Vector2(p1t, (p2.y - p0.y) / (dt1 + dt0));  // 中心差分

        var p2X_div1 = new Vector2(p2t, (p2.x - p1.x) / dt1);
        var p2Y_div1 = new Vector2(p2t, (p2.y - p1.y) / dt1);


        if (lerpType == LerpTyep.Hermite2Point)
        {
            if (_abortPointList.Count == 0)
            {
                finalLerpFunction = BuildLagrange3Point(p0X, p1X, p2X, p0Y, p1Y, p2Y);
            }
            else
            {
                finalLerpFunction = BuildHermite2Point(p0X, p1X, p0Y, p1Y, p0X_div1, p1X_div1, p0Y_div1, p1Y_div1);
            }
        }

        if (lerpType == LerpTyep.Lagrange3Point)
        {
            finalLerpFunction = BuildLagrange3Point(p0X, p1X, p2X, p0Y, p1Y, p2Y);
        }

        if (lerpType == LerpTyep.mix)
        {
            Vector2 dir1 = (p1 - p0).normalized;
            Vector2 dir2 = (p2 - p1).normalized;
            float dot = Vector2.Dot(dir1, dir2);
            float angle = Mathf.Acos(Mathf.Clamp(dot, -1f, 1f)) * Mathf.Rad2Deg;

            if (angle < 0.5f)
            {
                finalLerpFunction = BuildLinerLerpFun(p0, p1);
                debugColor = Color.red;
            }
            else if (angle < 10f)
            {
                finalLerpFunction = BuildLagrange3Point(p0X, p1X, p2X, p0Y, p1Y, p2Y);
                debugColor = Color.blue;
            }
            else if (angle < 40f) // 20-40度 - 混合拉格朗日和埃尔米特
            {
                float tWeight = (angle - 20f) / 20f; // 0->1

                Func<float, Vector2> lagrangeFun = BuildLagrange3Point(p0X, p1X, p2X, p0Y, p1Y, p2Y);
                Func<float, Vector2> hermiteFun = BuildHermite2Point(p0X, p1X, p0Y, p1Y, p0X_div1, p1X_div1, p0Y_div1, p1Y_div1);


                finalLerpFunction = t =>
                {
                    Vector2 lagrangePos = lagrangeFun(t);
                    Vector2 hermitePos = hermiteFun(t);
                    return Vector2.Lerp(lagrangePos, hermitePos, tWeight);
                };
                debugColor = Color.cyan;
            }
            else
            {
                finalLerpFunction = BuildHermite2Point(p0X, p1X, p0Y, p1Y, p0X_div1, p1X_div1, p0Y_div1, p1Y_div1);
                debugColor = Color.yellow;
            }

            if (enAbleDebugColor)
            {
                _paintBrushMat.SetColor("_Color", debugColor.Value);
            }
        }


        if (! enAbleDebugColor) debugColor = null;
        DrawAndPointListUpdate(finalLerpFunction, p0, p1, debugColor);
    }

    private void DrawAndPointListUpdate(Func<float, Vector2> finalLerpFunction, Vector2 p0, Vector2 p1, Color? debugColor = null)
    {
        DrawInterpolatedPoints(p0, p1, finalLerpFunction, debugColor);
        LastPoint abortPoint = _cachePointList[0];
        _cachePointList.RemoveAt(0);
        
        if (_abortPointList.Count == 1)
        {
            _abortPointList[0] = abortPoint;
        }
        else
        {
            _abortPointList.Add(abortPoint);
        }
    }


    private void DrawInterpolatedPoints(Vector2 p0, Vector2 p1, Func<float, Vector2> lerpFunction, Color? debugColor = null)
    {
        if (debugColor.HasValue)
        {
            _paintBrushMat.SetColor("_Color", debugColor.Value);
        }

        var dis = Vector2.Distance(p0, p1);

        float brushTexSize = _defaultBrushTex.width;
        float brushPixelSize = brushTexSize / _brushSize;

        float minPointCount = dis / brushPixelSize;

        float actualPointCount = Mathf.Max(minPointCount * 2f, 2);
        float step = dis / actualPointCount;

        for (float t = step; t < dis; t += step)
        {
            Vector2 pos = lerpFunction(t);
            Paint(pos);
        }

        if (debugColor.HasValue)
        {
            _paintBrushMat.SetColor("_Color", Color.black);
        }
        Paint(p0);
        Paint(p1);
    }


    private static Func<float, Vector2> BuildLinerLerpFun(Vector2 p0, Vector2 p1)
    {
        float totalDistance = Vector2.Distance(p0, p1);
        return t =>  
        {
            float param = t / totalDistance; 
            return Vector2.Lerp(p0, p1, param);
        };
    }

    private static Func<float, Vector2> BuildLagrange3Point(Vector2 p0X, Vector2 p1X, Vector2 p2X, Vector2 p0Y, Vector2 p1Y, Vector2 p2Y)
    {
        Func<float, Vector2> lerpFunction;
        var xFunc = PaintCalUtil.BuildPointConstraintMathFun(p0X, p1X, p2X);
        var yFunc = PaintCalUtil.BuildPointConstraintMathFun(p0Y, p1Y, p2Y);
        lerpFunction = PaintCalUtil.BuildVectorValueFun(xFunc, yFunc);
        return lerpFunction;
    }

    private static Func<float, Vector2> BuildHermite2Point(Vector2 p0X, Vector2 p1X, Vector2 p0Y, Vector2 p1Y, Vector2 p0X_div1, Vector2 p1X_div1, Vector2 p0Y_div1, Vector2 p1Y_div1)
    {
        Func<float, Vector2> lerpFunction;
        var xFunc = PaintCalUtil.BuildMixConstraintMathFun(p0X, p0X_div1, p1X, p1X_div1);
        var yFunc = PaintCalUtil.BuildMixConstraintMathFun(p0Y, p0Y_div1, p1Y, p1Y_div1);
        lerpFunction = PaintCalUtil.BuildVectorValueFun(xFunc, yFunc);
        return lerpFunction;
    }
}
