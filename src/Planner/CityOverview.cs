using System.Windows;
using System.Windows.Controls;

namespace Atelier;

internal sealed partial class CityPage
{
    private readonly Button overviewButton=Overlay("全图"),deckLayer=Overlay("收起高架");
    private bool HasStations=>Estate.Decks.Any(d=>d>0);
    internal Button MapButton=>mode==5?overviewButton:views[6];
    internal Button DeckLayerButton=>deckLayer;
    private void OpenMap()
    {
        if(mode!=0)SetMode(0);
        if(World.View!=6 || !World.ShowCityDecks)World.SetView(6);
    }
    private void ToggleDeckLayer()
    {
        World.ShowCityDecks=!World.ShowCityDecks;
        CameraChanged();
    }
    private void CameraChanged()
    {
        GuidanceChanged?.Invoke();
        if(mode<5 && World.ActiveScene is {} current)
        {
            bool show=World.ShowCityDecks && HasStations;
            if(show && mode==4 && chosen>=0)ChooseTool(-1);
            // 平移、旋转、停转沿用当前图层。仅在显示状态变化时替换网格。
            if(current.Estate.Overview!=show){RefreshView();return;}
        }
        UpdateTools();
    }
    private void UpdateDeckLayer()
    {
        deckLayer.Visibility=mode<5 && HasStations && World.View is not (2 or 3 or 4)
            ?Visibility.Visible:Visibility.Collapsed;
        deckLayer.Content=World.ShowCityDecks?"收起高架":"显示高架";
        deckLayer.ToolTip=World.ShowCityDecks?"只看地面，已建高架和轨桥仍保留":
            "显示已建升降台、工位和轨桥，地面施工会切到「查看地块」";
    }
}
