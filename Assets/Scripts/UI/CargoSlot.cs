using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.EventSystems;

public class CargoSlot : MonoBehaviour, IDropHandler
{
    [SerializeField]
    private NavalUnit ship;

    [SerializeField]
    private int holdId;

    [SerializeField]
    private CargoDrag cargoDrag;
    public CargoDrag CargoDrag { get { return cargoDrag; } set { cargoDrag = value; } }

    [SerializeField]
    private UIManager uiMgr;

    [SerializeField]
    private GameManager gameMgr;

    [SerializeField]
    private EuropeManager EUMgr;

    void Awake()
    {
        uiMgr = UIManager.instance;
        gameMgr = GameManager.instance;
        EUMgr = EuropeManager.instance;
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void SlotInit(NavalUnit ship, int holdId)
    {
        this.ship = ship;
        this.holdId = holdId;
    }

    public void OnDrop(PointerEventData eventData)
    {
        //Debug.Log($"Drop on Slot:{holdId}");

        if (ship.CargoList.Count > holdId)//there's something in this hold
        {
            if (ship.CargoList[holdId].Quantity >= 100)
                return;
        }
        GameObject obj = eventData.pointerDrag;
        StockDrag stockDrag = obj.GetComponent<StockDrag>();

        if (stockDrag == null || stockDrag.Cargo == null || stockDrag.Cargo.Quantity <= 0)
            return;

        int initialQty = stockDrag.Cargo.Quantity;
        if (uiMgr.InEurope)
        {
            int askPrice = EUMgr.EuropeStocks[stockDrag.Cargo.ProductID].AskPrice;
            if (askPrice > 0 && gameMgr.PlayerFaction.Money < askPrice)
                return;

            if (askPrice > 0 && gameMgr.PlayerFaction.Money < initialQty * askPrice)
            {
                int affordable = gameMgr.PlayerFaction.Money / askPrice;
                if (affordable <= 0)
                    return;

                int unbought = initialQty - affordable;
                stockDrag.Cargo.Quantity = affordable;
                int left = ship.AddCargo(holdId, stockDrag.Cargo);
                int bought = affordable - left;
                if (bought > 0)
                {
                    uiMgr.UpdateCargoSlots(ship, uiMgr.CargoSlotsEurope);
                    gameMgr.PlayerFaction.Money -= bought * askPrice;
                    uiMgr.UpdateMoneyEuropeText();
                    EUMgr.UpdateEuropePrice(stockDrag.Cargo.ProductID);
                }
                stockDrag.Cargo.Quantity = unbought + left;
                return;
            }
        }

        int cargoLeft = ship.AddCargo(holdId, stockDrag.Cargo);
        int addedQty = initialQty - cargoLeft;

        if (uiMgr.InEurope)
        {
            if (addedQty > 0)
            {
                uiMgr.UpdateCargoSlots(ship, uiMgr.CargoSlotsEurope);
                //Buy from market
                gameMgr.PlayerFaction.Money -=
                    addedQty * EUMgr.EuropeStocks[stockDrag.Cargo.ProductID].AskPrice;

                uiMgr.UpdateMoneyEuropeText();

                EUMgr.UpdateEuropePrice(stockDrag.Cargo.ProductID);
            }
        }
        else if (addedQty > 0)
            uiMgr.UpdateCargoSlots(ship, uiMgr.CargoSlots);

        stockDrag.Cargo.Quantity = cargoLeft;
    }
}
