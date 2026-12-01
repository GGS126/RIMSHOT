using UnityEngine;using UnityEngine.UI;
namespace Rimshot
{
    public sealed partial class StageMenuPanels
    {
        private static Font headingFont,displayFont;
        private static Font HeadingFont => headingFont!=null?headingFont:headingFont=Resources.Load<Font>("Menu/NanumGothic-Bold");
        private static Font DisplayFont => displayFont!=null?displayFont:displayFont=Resources.Load<Font>("Menu/Rajdhani-Bold");
        private static readonly Color MenuInk=new Color32(10,18,30,255);
        private static readonly Color MenuMuted=new Color32(161,183,204,255);
        private static readonly Color MenuAccent=new Color32(82,222,204,255);
        private static Image MenuRule(RectTransform parent,string name,float x,float y,float width,float height,Color tint)
        {
            var image=Rect(name,parent,x,y,width,height).gameObject.AddComponent<Image>();image.color=tint;image.raycastTarget=false;return image;
        }
        private void SkinPanel(RectTransform panel,float width,float height)
        {
            var background=panel.GetComponent<Image>() ?? panel.GetComponentInChildren<Image>();
            if(background!=null)background.color=MenuInk;
            MenuRule(panel,"Panel Header",0,height*.5f-3,width,3,MenuAccent);
            MenuRule(panel,"Panel Footer",0,-height*.5f+3,width,2,new Color(.16f,.27f,.36f));
            MenuRule(panel,"Panel Edge L",-width*.5f+1,0,2,height,new Color(.16f,.27f,.36f));
            MenuRule(panel,"Panel Edge R",width*.5f-1,0,2,height,new Color(.16f,.27f,.36f));
        }
        private static void SkinButton(Button button,bool primary)
        {
            var colors=button.colors;colors.normalColor=primary?MenuAccent:new Color32(28,46,65,255);
            colors.highlightedColor=primary?new Color32(152,247,227,255):new Color32(47,87,105,255);
            colors.pressedColor=colors.highlightedColor;colors.selectedColor=colors.highlightedColor;
            colors.disabledColor=new Color32(29,37,48,255);button.colors=colors;
            button.targetGraphic.color=colors.normalColor;
            var caption=button.GetComponentInChildren<Text>();if(caption!=null){caption.color=primary?MenuInk:Color.white;caption.font=HeadingFont!=null?HeadingFont:MenuFont;}
        }
        private void PolishHome()
        {
            var panel=(RectTransform)home.transform;SkinPanel(panel,panel.sizeDelta.x,panel.sizeDelta.y);
            foreach(var text in home.GetComponentsInChildren<Text>())
            {
                text.font=MenuFont;text.lineSpacing=1.1f;
                if(text.name=="Title"){text.font=DisplayFont!=null?DisplayFont:HeadingFont;text.fontSize=100;text.lineSpacing=1f;text.verticalOverflow=VerticalWrapMode.Overflow;text.rectTransform.sizeDelta=new Vector2(700,150);text.color=Color.white;text.rectTransform.anchoredPosition=new Vector2(0,91);}
                else if(text.name=="Eyebrow"){text.text="VIRTUAL DRUM STAGE";text.fontSize=18;text.color=MenuAccent;}
                else if(text.name=="Subtitle"){text.text="비트를 치고, 무대를 채우세요";text.fontSize=25;text.color=MenuMuted;}
                else if(text.name=="Input Hint"){text.fontSize=20;text.color=MenuMuted;}
            }
            foreach(var image in home.GetComponentsInChildren<Image>())
                if(image.name is "Left Trim" or "Right Trim")image.color=new Color(.12f,.22f,.30f);
            playButton.GetComponent<RectTransform>().anchoredPosition+=new Vector2(0,12);
            SkinButton(playButton,true);
        }
    }
}
