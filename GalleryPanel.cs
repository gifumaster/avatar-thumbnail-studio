using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

// Fixed tile dimensions include the padding, border and margin in Studio.xaml.
public sealed class GalleryPanel:VirtualizingPanel,IScrollInfo {
    const double TileWidth=228,TileHeight=176;
    int columns=1;
    public static ItemsPanelTemplate Template(){
        return new ItemsPanelTemplate(new FrameworkElementFactory(typeof(GalleryPanel)));
    }
    protected override Size MeasureOverride(Size available){
        var owner=ItemsControl.GetItemsOwner(this);
        int count=owner.Items.Count;
        double width=double.IsInfinity(available.Width)?TileWidth:available.Width;
        columns=Math.Max(1,(int)(width/TileWidth));
        double extent=Math.Ceiling((double)count/columns)*TileHeight;
        double height=double.IsInfinity(available.Height)?extent:available.Height;
        if(ViewportWidth!=width||ViewportHeight!=height||ExtentHeight!=extent){
            ViewportWidth=width;ViewportHeight=height;ExtentHeight=extent;
            VerticalOffset=Math.Min(VerticalOffset,Math.Max(0,extent-height));
            if(ScrollOwner!=null)ScrollOwner.InvalidateScrollInfo();
        }
        int start=Math.Max(0,(int)(VerticalOffset/TileHeight)-1)*columns;
        int end=Math.Min(count,((int)Math.Ceiling((VerticalOffset+height)/TileHeight)+1)*columns);
        var children=InternalChildren;
        var gen=ItemContainerGenerator;
        for(int i=children.Count-1;i>=0;i--){
            var pos=new GeneratorPosition(i,0);
            int index=gen.IndexFromGeneratorPosition(pos);
            if(index>=start&&index<end)continue;
            gen.Remove(pos,1);
            RemoveInternalChildRange(i,1);
        }
        var first=gen.GeneratorPositionFromIndex(start);
        int slot=first.Offset==0?first.Index:first.Index+1;
        using(gen.StartAt(first,GeneratorDirection.Forward,true)){
            for(int i=start;i<end;i++,slot++){
                bool fresh;
                var child=(UIElement)gen.GenerateNext(out fresh);
                if(fresh){
                    InsertInternalChild(slot,child);
                    gen.PrepareItemContainer(child);
                }
                child.Measure(new Size(TileWidth,TileHeight));
            }
        }
        return new Size(width,height);
    }
    protected override Size ArrangeOverride(Size size){
        for(int i=0;i<InternalChildren.Count;i++){
            int n=ItemContainerGenerator.IndexFromGeneratorPosition(new GeneratorPosition(i,0));
            InternalChildren[i].Arrange(new Rect(n%columns*TileWidth,n/columns*TileHeight-VerticalOffset,TileWidth,TileHeight));
        }
        return size;
    }
    protected override void OnItemsChanged(object sender,ItemsChangedEventArgs args){
        base.OnItemsChanged(sender,args);
        if(args.ItemUICount>0){
            var pos=args.Action==System.Collections.Specialized.NotifyCollectionChangedAction.Move?args.OldPosition:args.Position;
            if(pos.Index>=0)RemoveInternalChildRange(pos.Index,args.ItemUICount);
        }
        InvalidateMeasure();
    }
    protected override void BringIndexIntoView(int index){
        double top=index/columns*TileHeight;
        if(top<VerticalOffset)SetVerticalOffset(top);
        else if(top+TileHeight>VerticalOffset+ViewportHeight)SetVerticalOffset(top+TileHeight-ViewportHeight);
    }
    public Rect MakeVisible(Visual visual,Rect rectangle){
        var item=ItemsControl.ContainerFromElement(ItemsControl.GetItemsOwner(this),visual);
        if(item!=null){
            int slot=InternalChildren.IndexOf(item as UIElement);
            if(slot>=0)BringIndexIntoView(ItemContainerGenerator.IndexFromGeneratorPosition(new GeneratorPosition(slot,0)));
        }
        return rectangle;
    }
    public ScrollViewer ScrollOwner{get;set;}
    public bool CanHorizontallyScroll{get;set;}
    public bool CanVerticallyScroll{get;set;}
    public double ExtentWidth{get{return ViewportWidth;}}
    public double ExtentHeight{get;private set;}
    public double ViewportWidth{get;private set;}
    public double ViewportHeight{get;private set;}
    public double HorizontalOffset{get{return 0;}}
    public double VerticalOffset{get;private set;}
    public void SetVerticalOffset(double value){
        double offset=Math.Max(0,Math.Min(value,ExtentHeight-ViewportHeight));
        if(VerticalOffset==offset)return;
        VerticalOffset=offset;
        if(ScrollOwner!=null)ScrollOwner.InvalidateScrollInfo();
        InvalidateMeasure();
    }
    public void LineUp(){SetVerticalOffset(VerticalOffset-40);}
    public void LineDown(){SetVerticalOffset(VerticalOffset+40);}
    public void MouseWheelUp(){SetVerticalOffset(VerticalOffset-TileHeight);}
    public void MouseWheelDown(){SetVerticalOffset(VerticalOffset+TileHeight);}
    public void PageUp(){SetVerticalOffset(VerticalOffset-ViewportHeight);}
    public void PageDown(){SetVerticalOffset(VerticalOffset+ViewportHeight);}
    public void SetHorizontalOffset(double value){}
    public void LineLeft(){}
    public void LineRight(){}
    public void MouseWheelLeft(){}
    public void MouseWheelRight(){}
    public void PageLeft(){}
    public void PageRight(){}
}
