#include "OrbitPaint.h"
#include "Fonts/CompositeFont.h"
#include "Containers/StringConv.h"
#include "HAL/FileManager.h"
#if PLATFORM_WINDOWS
#include "Windows/WindowsHWrapper.h"
#endif

namespace Atlas {
namespace {
TSharedRef<const FCompositeFont> DesktopFamily(){
#if PLATFORM_WINDOWS
    // Use local UI faces, not a redistributed font. Streaming keeps both CJK
    // collections out of the package and avoids allocating their full contents.
    WCHAR directory[MAX_PATH];
    const UINT count=GetWindowsDirectoryW(directory,UE_ARRAY_COUNT(directory));
    if(count&&count<UE_ARRAY_COUNT(directory)){
        const FString folder=FPaths::Combine(FString(directory),TEXT("Fonts"));
        const FString normal=folder/TEXT("msyh.ttc");
        const FString bold=folder/TEXT("msyhbd.ttc");
        if(IFileManager::Get().FileSize(*normal)>0 && IFileManager::Get().FileSize(*bold)>0){
            auto family=MakeShared<FCompositeFont>();
            auto face=[&](FName name,const FString& path){
                // The second face of each Windows YaHei collection is the UI variant.
                auto& entry=family->DefaultTypeface.Fonts.Emplace_GetRef(name);
                entry.Font=FFontData(path,EFontHinting::Default,EFontLoadingPolicy::Stream,1);
            };
            face(TEXT("Regular"),normal);
            face(TEXT("Bold"),bold);
            family->FallbackTypeface.Typeface=FCoreStyle::GetDefaultFont()->DefaultTypeface;
            return family;
        }
    }
#endif
    return FCoreStyle::GetDefaultFont();
}
}

FSlateFontInfo Typeface(float pixels,bool bold){
    static const TSharedRef<const FCompositeFont> family=DesktopFamily();
    static const FName regularName(TEXT("Regular")), boldName(TEXT("Bold"));
    return FSlateFontInfo(family,pixels*(72.f/FontConstants::RenderDPI),bold?boldName:regularName);
}

void Paint::Text(float x,float y,FString text,float size,uint32 color,bool bold,float limit,float align){
    if(text.IsEmpty())return;
    const float scale=PixelScale();
    const float slot=limit*scale;
    // Round exactly once, in output pixels. Leave Slate the fractional point size.
    // A physical floor protects small CJK strokes when the design grid shrinks.
    const int minPx=size>=17?15:size>=15?14:size>=13?13:11;
    const float requested=FMath::Max(size*scale,float(minPx))*UiScale;
    int px=FMath::Max(minPx-1,FMath::RoundToInt(requested));
    const int smallest=FMath::Min(px,FMath::Max(size<14?10:12,FMath::RoundToInt(size*scale*FMath::Min(1.f,UiScale))));
    auto face=[&](int value){return Typeface(value/Dpi,bold&&value>=14);};
    auto font=face(px);
    auto width=[&](const FString& value){return float(Measures->Measure(value,font,Dpi).X);};
    float measured=(limit>0||align>0)?width(text):0.f;
    if(limit>0&&measured>slot){
        if(px>smallest){
            px=FMath::Clamp(FMath::FloorToInt(px*slot/measured),smallest,px-1);
            font=face(px);
            measured=width(text);
            if(measured>slot&&px>smallest){font=face(--px);measured=width(text);}
        }
        if(measured>slot){
            int lo=0,hi=text.Len();
            while(hi-lo>1){
                const int mid=(lo+hi)/2;
                if(width(text.Left(mid)+TEXT("…"))>slot)hi=mid;
                else lo=mid;
            }
            if(lo>0&&StringConv::IsHighSurrogate(text[lo-1]))--lo;
            text=text.Left(lo)+TEXT("…");
            measured=width(text);
            if(measured>slot)return;
        }
    }
    const float line=Measures->GetMaxCharacterHeight(font,Dpi);
    P pos=ToLocal(P(x,y+size*.64f));
    const auto base=Geo.GetAccumulatedLayoutTransform().GetTranslation();
    // Snap the anchor after applying window DPI, alignment and the letterbox offset.
    pos.X=(FMath::RoundToFloat(base.X+pos.X*Dpi-measured*align)-base.X)/Dpi;
    pos.Y=(FMath::RoundToFloat(base.Y+pos.Y*Dpi-line*.5f)-base.Y)/Dpi;
    FSlateDrawElement::MakeText(Out,Layer+1,Geo.ToPaintGeometry(P(1480*S,90*S),FSlateLayoutTransform(pos)),
        text,font,ESlateDrawEffect::None,FLinearColor::FromSRGBColor(Ink(color)));
}
}
