using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UIElements;

public class Mole: BasePlayer
{
    [SerializeField] private List<GameObject> associatedMoleObjects = new List<GameObject>(); //list of all objects/button associated with th emole so we can deactivate them
    
    protected override void Awake()
    {
        intesityOfGlobal = 0f;
        base.Awake();
    }

    void Update()
    {
        //if(){}
    
    }

    public override void setUp()
    {
        base.setUp();
        associatedMoleObjects.ForEach(x => x.SetActive(true));
        Debug.Log("Entering Mole Setup");
    }
    public override void block()
    {
        base.block();
        associatedMoleObjects.ForEach(x => x.SetActive(false));
    }

}