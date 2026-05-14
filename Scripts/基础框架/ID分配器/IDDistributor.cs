using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class IDDistributor
{
    private static IDDistributor instance = new IDDistributor();
    public static IDDistributor Instance => instance;
    
    private int ID = -1;

    public int GetID()
    {
        ID++;
        return this.ID;
    }
}
