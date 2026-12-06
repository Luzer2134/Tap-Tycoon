using TMPro;
using UnityEngine;
using UnityEngine.UI;


public class SkinItemUI : MonoBehaviour
{
    public Image icon;                 
    public TextMeshProUGUI nameText;    
    public TextMeshProUGUI priceText;   
    public string pricePrefix = "";   
    public GameObject priceRoot;       
    public GameObject equippedMark;     
    public Button actionButton;     
    public TextMeshProUGUI actionText;  
}