using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.UI;

public class FlipUI : MonoBase
{
    public List<Image> Images;

    [Button]
    public void FlipX()
    {
        foreach (var img in Images)
        {
            if (img != null)
            {
                img.rectTransform.Rotate(new Vector3(180, 0, 0));
            }
        }
    }

    [Button]
    public void FlipY()
    {
        foreach (var img in Images)
        {
            if (img != null)
            {
                img.rectTransform.Rotate(new Vector3(0, 180, 0));
            }
        }
    }

    [Button]
    public void FlipZ()
    {
        foreach (var img in Images)
        {
            if (img != null)
            {
                img.rectTransform.Rotate(new Vector3(0, 0, 180));
            }
        }
    }
}
