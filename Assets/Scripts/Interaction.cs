using UnityEngine;
using System;

public class Interaction : Interactive
{
    public Action<GameObject> interactFunction;

    public new void Interact()
    {
        interactFunction.Invoke(gameObject);
    }
}
