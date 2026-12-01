using UnityEngine;
namespace LetterRun2D
{
    public static class AdventureTown
    {
        public static void Build(DeliveryGame game)
        {
            // Remove only the old static arena. Characters, triggers and game/UI objects stay alive.
            string[] names={"Grass","Paving","Paving tile","Road","Road dash","Crosswalk","Side fence","End fence","Tree","Post office","꽃집","공원 쉼터"};
            foreach(var sr in game.GetComponentsInChildren<SpriteRenderer>(true))
                if(System.Array.IndexOf(names,sr.name)>=0)sr.gameObject.SetActive(false);
            var root=new GameObject("Expanded village").transform;root.SetParent(game.transform,false);
            Draw(root,"Meadow","square",Vector2.zero,new Vector2(22,28),new Color32(94,145,106,255),-30);
            // Soft grass variation rather than a giant checkerboard.
            for(int x=-10;x<=10;x++)for(int y=-13;y<=13;y++)
                if((x*7+y*3)%5==0)Draw(root,"Grass patch","square",new Vector2(x,y),new Vector2(.8f,.7f),new Color32(99,150,110,255),-29);
            Draw(root,"North south footpath","square",Vector2.zero,new Vector2(2,27),new Color32(219,205,166,255),-20);
            foreach(float y in new[]{10f,2f,-8f})Draw(root,"District path","square",new Vector2(0,y),new Vector2(20,1.8f),new Color32(219,205,166,255),-20);
            foreach(float x in new[]{-7f,7f})Draw(root,"Side footpath","square",new Vector2(x,0),new Vector2(1.6f,24),new Color32(219,205,166,255),-21);
            foreach(float y in new[]{-3f,5f})
            {
                Draw(root,"Village road","square",new Vector2(0,y),new Vector2(21,1.25f),new Color32(63,79,87,255),-10);
                for(int x=-10;x<=10;x+=2)Draw(root,"Lane marking","square",new Vector2(x,y),new Vector2(.55f,.055f),new Color32(238,211,150,255),-9);
                foreach(float x in new[]{-7f,0f,7f})for(int n=-2;n<=2;n++)Draw(root,"Pedestrian crossing","square",new Vector2(x,y+n*.22f),new Vector2(.9f,.12f),new Color32(239,234,211,255),-8);
            }
            Building(root,"Village post office",new Vector2(0,11.5f),new Color32(243,211,146,255));
            Building(root,"Flower shop",new Vector2(7,3.5f),new Color32(240,181,173,255));
            Building(root,"Garden shed",new Vector2(-7,-6.5f),new Color32(180,212,163,255));
            foreach(Vector2 p in new[]{new Vector2(-7,10),new Vector2(7,10),new Vector2(-4,11.5f),new Vector2(4,-11.5f),new Vector2(7,-10)})Building(root,"Village home",p,Color.white);
            // Garden beds, pond and benches distinguish destinations.
            Draw(root,"Park pond","square",new Vector2(-4,-8),new Vector2(2.7f,2),new Color32(111,181,188,255),-19);
            Draw(root,"Pond glint","square",new Vector2(-4,-7.8f),new Vector2(1.7f,.1f),new Color32(187,220,211,255),-18);
            for(int i=0;i<4;i++)
            {
                Draw(root,"Flower bed","square",new Vector2(4.7f+i*.7f,1),new Vector2(.5f,.45f),new Color32(111,91,69,255),-15);
                Draw(root,"Flowers","square",new Vector2(4.7f+i*.7f,1.12f),new Vector2(.25f,.2f),i%2==0?new Color32(239,145,151,255):new Color32(244,214,126,255),-14);
            }
            foreach(Vector2 p in new[]{new Vector2(-9,-6),new Vector2(-3,-11),new Vector2(9,7),new Vector2(-9,7),new Vector2(3,10),new Vector2(9,-6),new Vector2(-3,1)})
                Draw(root,"Village tree","tree",p,Vector2.one*1.15f,Color.white,0);
            foreach(float x in new[]{-10.8f,10.8f})Wall(root,new Vector2(x,0),new Vector2(.2f,28));
            foreach(float y in new[]{-13.8f,13.8f})Wall(root,new Vector2(0,y),new Vector2(22,.2f));
            for(int i=0;i<game.obstacles.Length;i++)
            {
                float y=i==0?5:-3;var car=game.obstacles[i];car.startPoint=new Vector2(i==0?-10:10,y);car.endPoint=new Vector2(-car.startPoint.x,y);
            }
            Vector2[] stops={new Vector2(0,-9),new Vector2(0,8),new Vector2(7,1),new Vector2(-7,-8)};
            var original=game.GetComponentInChildren<Mailbox>(true);
            for(int i=0;i<stops.Length;i++)
            {
                var box=i==0?original:Object.Instantiate(original,game.transform);
                box.name="District mailbox "+i;box.gameObject.SetActive(true);box.destination=-1;box.transform.position=stops[i];
            }
            game.player.spawnPoint=new Vector2(0,-10);game.Bicycle.laneHeights=new[]{2f,-8f,10f};
            var camera=game.GetComponentInChildren<CameraFrame2D>();if(camera!=null){camera.mapWidth=9;camera.mapHeight=11.6f;camera.follow=game.player.transform;camera.worldHalfSize=new Vector2(11,14);}
        }
        static SpriteRenderer Draw(Transform parent,string name,string sprite,Vector2 pos,Vector2 scale,Color color,int order)
        {var obj=new GameObject(name);obj.transform.SetParent(parent,false);obj.transform.position=pos;obj.transform.localScale=scale;var sr=obj.AddComponent<SpriteRenderer>();sr.sprite=Resources.Load<Sprite>("Sprites/"+sprite);sr.color=color;sr.sortingOrder=order;return sr;}
        static void Wall(Transform root,Vector2 pos,Vector2 size)
        {var sr=Draw(root,"Village boundary","square",pos,size,new Color32(118,95,74,255),1);sr.gameObject.AddComponent<BoxCollider2D>();}
        static void Building(Transform root,string name,Vector2 pos,Color color)
        {
            var sr=Draw(root,name,"building",pos,Vector2.one*1.25f,color,0);
            // A small solid footprint leaves the front walkway and NPC interaction areas free.
            var box=sr.gameObject.AddComponent<BoxCollider2D>();box.size=new Vector2(1.3f,.65f);box.offset=new Vector2(0,.2f);
            int job=name=="Village post office"?0:name=="Flower shop"?1:name=="Garden shed"?2:-1;
            if(job>=0){var npc=Draw(root,"Resident","courier_down",pos+new Vector2(1.1f,-.9f),Vector2.one,Color.white,110);npc.sprite=ResidentArt.Get(job);}

        }
    }
}
