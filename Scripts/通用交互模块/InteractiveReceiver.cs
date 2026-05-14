using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Color = System.Drawing.Color;

public class InteractiveReceiver : MonoBehaviour
{
    [Header("基础设置")]
    [Header("交互选项预制体")] public GameObject interactionOptionPrefab;
    [Header("交互按键")] public KeyCode key = KeyCode.F;
    [Header("滚轮灵敏度")] public float scrollWheelSensitivity = 1;
    
    private float selectCooldown = 1;
    private int index = 0, preIndex = 0;
    
    private bool initialized = false;
    private Transform root;
    private Transform optionsArea;
    private Transform arrow;

    private void Start()
    {
        AddressableManager.Instance.LoadAssetAsync<GameObject>("Interaction Area", (asset) =>
        {
            root = Instantiate(asset).transform;
            
            root.SetParent(this.transform, false);
            optionsArea = root.Find("Area/Options");
            arrow = root.Find("Area/Arrow/Arrow");
            arrow.gameObject.SetActive(false);
            initialized = true;
        });
    }

    private void Update()
    {
        selectCooldown -= Time.deltaTime * scrollWheelSensitivity;
        
        if (selectCooldown <= 0)
        {
            float scrollInput = Input.GetAxis("Mouse ScrollWheel");

            if (scrollInput > 0 && index > 0)
            {
                index--;
                selectCooldown = 1;
            }
            else if (scrollInput < 0 && index < options.Count - 1)
            {
                index++;
                selectCooldown = 1;
            }
        }
        
        index = Mathf.Clamp(index, 0, options.Count - 1 > 0 ? options.Count - 1 : 0);

        if (preIndex != index && options.Count > 0)
        {
            for (int i = 0; i < options.Count; i++)
            {
                if(i != index) options[i].animator.SetTrigger("Unselected");
                else options[i].animator.SetTrigger("Selected");
            }
            
            preIndex = index;
        }
        
        if(options.Count > 0) arrow.position = new Vector3(arrow.transform.position.x, options[index].animator.transform.position.y, arrow.transform.position.z);

        if (Input.GetKeyDown(key))
        {
            if (options.Count > 0)
            {
                options[index].animator.SetTrigger("Click");
                options[index].action.Invoke();
            }
        }
    }

    //事件，交互显示文本
    private Dictionary<UnityAction, OptionInformation> actionTable = new Dictionary<UnityAction, OptionInformation>();
    
    public void AddInteractionEvent(UnityAction action, OptionInformation info = null)
    {
        if(action == null) return;
        
        if(!actionTable.ContainsKey(action))
        {
            actionTable.Add(action, info ?? new OptionInformation() { action = action });
            
            if(initialized) UpdateInteractionList();
        }
    }

    public void RemoveInteractionEvent(UnityAction action)
    {
        if(action == null) return;
        
        if (actionTable.ContainsKey(action))
        {
            actionTable.Remove(action);
            
            if(initialized) UpdateInteractionList();
        }
    }
    
    private List<OptionComponments> options = new List<OptionComponments>();
    
    private void UpdateInteractionList()
    {
        //清除之前的显示表，遍历事件表，重新生成    生成选项预制体，预制体上必须带有交互选项的基类，通过基类上带有的Text、交互键位图、animator,交互预制体必须带有animator，animator最好有unselected，selected，click状态
        for (int i = 0; i < options.Count; i++)
        {
            options[i].animator.SetTrigger("Unselected");
            ObjectsPool.Instance.ReturnObjectToPool(options[i].animator.gameObject);
        }
        
        options.Clear();

        foreach (KeyValuePair<UnityAction, OptionInformation> info in actionTable)
        {
            ObjectsPool.Instance.GetObjectFromPool(interactionOptionPrefab, optionsArea, (obj) =>
            {
                Animator animator = obj.GetComponent<Animator>();
                Image image = obj.transform.Find("Icon").GetComponent<Image>();
                TMP_Text text = obj.transform.Find("Text").GetComponent<TMP_Text>();
                
                if(info.Value.sprite != null) image.sprite = info.Value.sprite;
                text.text = info.Value.text;
                
                options.Add(new OptionComponments(animator, image, text, info.Key));
            });
        }

        index = 0;
        
        if (options.Count > 0)
        {
            options[index].animator.SetTrigger("Selected");
            arrow.gameObject.SetActive(true);
        }
        else
        {
            arrow.gameObject.SetActive(false);
        }
    }
}

public class OptionComponments
{
    public Animator animator;
    public Image image;
    public TMP_Text text;
    public UnityAction action;

    public OptionComponments(Animator animator, Image image, TMP_Text text, UnityAction action)
    {
        this.animator = animator;
        this.image = image;
        this.text = text;
        this.action = action;
    }
}