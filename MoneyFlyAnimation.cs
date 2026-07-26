using System;
using UnityEngine;
using DG.Tweening;

namespace DreamHotel.MoneyStackSystem
{
    /// <summary>
    /// Utility class that uses DOTween to animate money bundles flying in a smooth parabolic arc.
    /// </summary>
    public static class MoneyFlyAnimation
    {
        /// <summary>
        /// Animates the transform in a parabolic arc from start to end position.
        /// </summary>
        public static void Fly(Transform target, Vector3 startPos, Vector3 endPos, float duration, float arcHeight, Action onComplete)
        {
            if (target == null)
            {
                onComplete?.Invoke();
                return;
            }

            // Ensure start conditions
            target.position = startPos;
            target.localScale = Vector3.one;

            // X/Z linear movement
            target.DOMoveX(endPos.x, duration).SetEase(Ease.Linear);
            target.DOMoveZ(endPos.z, duration).SetEase(Ease.Linear);

            // Parabolic Y movement (peak at center of duration)
            float peakY = Mathf.Max(startPos.y, endPos.y) + arcHeight;
            Sequence ySeq = DOTween.Sequence();
            ySeq.Append(target.DOMoveY(peakY, duration * 0.5f).SetEase(Ease.OutQuad));
            ySeq.Append(target.DOMoveY(endPos.y, duration * 0.5f).SetEase(Ease.InQuad));

            // Visual scaling polish (shrink slightly as it gets collected/arrives)
            Sequence scaleSeq = DOTween.Sequence();
            scaleSeq.Append(target.DOScale(Vector3.one * 1.1f, duration * 0.3f).SetEase(Ease.OutQuad));
            scaleSeq.Append(target.DOScale(Vector3.one * 0.75f, duration * 0.7f).SetEase(Ease.InQuad));

            // Combine sequences and trigger completion callback
            Sequence masterSeq = DOTween.Sequence();
            masterSeq.Join(ySeq)
                     .Join(scaleSeq)
                     .OnComplete(() => onComplete?.Invoke());
        }
    }
}
