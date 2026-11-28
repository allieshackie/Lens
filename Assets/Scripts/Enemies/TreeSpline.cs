using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Animations.Rigging;
using UnityEngine.Splines;

public class TreeSpline : MonoBehaviour
{
    [SerializeField] private SplineAnimate[] _splineAnimates;
    [SerializeField] private Rig _rig;
    [SerializeField] private float _waitAtBottom = 2f;
    [SerializeField] private float _removeConstraintDuration = 0.2f;

    public event Action OnComplete;

    private bool _descentComplete;
    private float[] _initialProgress;
    // We use 3 spline animates: head IK, body and tail IK, the headIK will finish first
    // and needs to be the indicator that the spline has ended
    private SplineAnimate _firstToFinish;

    private void Awake()
    {
        _initialProgress = new float[_splineAnimates.Length];
        for (int i = 0; i < _splineAnimates.Length; i++)
        {
            SplineAnimate splineAnim = _splineAnimates[i];
            splineAnim.PlayOnAwake = false;
            _initialProgress[i] = splineAnim.StartOffset;
        }
        _firstToFinish = _splineAnimates[0];
        _firstToFinish.Completed += OnDescentComplete;
    }

    public void Init(SplineContainer spline)
    {
        for (int i = 0; i < _splineAnimates.Length; i++)
        {
            SplineAnimate splineAnim = _splineAnimates[i];
            splineAnim.Container = spline;
            splineAnim.StartOffset = 0f;
        }

        StartDescent();
    }

    private void StartDescent()
    {
        for (int i = 0; i < _splineAnimates.Length; i++)
        {
            SplineAnimate splineAnim = _splineAnimates[i];
            splineAnim.Restart(false);
            // The spline animates have some starting offset so that the head leads and body/tail follow behind, we need to set that offset value 
            // to the normalized time or else it doesn't look correct
            splineAnim.NormalizedTime = _initialProgress[i];
            splineAnim.Play();
        }
    }

    private void OnDescentComplete()
    {
        if (_descentComplete)
        {
            return;
        }

        _descentComplete = true;
        foreach (SplineAnimate splineAnim in _splineAnimates)
        {
            splineAnim.Pause();
            splineAnim.enabled = false;
        }
        StartCoroutine(FinishDescent());
    }

    private IEnumerator FinishDescent()
    {
        yield return new WaitForSeconds(_waitAtBottom);
        yield return RemoveConstraint();

        OnComplete?.Invoke();
    }

    private IEnumerator RemoveConstraint()
    {
        float startWeight = _rig.weight;
        float elapsed = 0f;

        while (elapsed < _removeConstraintDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / _removeConstraintDuration);
            _rig.weight = Mathf.SmoothStep(startWeight, 0, t);
            yield return null;
        }

        _rig.weight = 0;
    }

    private void OnDestroy()
    {
        if (_firstToFinish != null)
        {
            _firstToFinish.Completed -= OnDescentComplete;
        }
    }
}
