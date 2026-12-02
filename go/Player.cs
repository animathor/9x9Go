namespace Player;
using go.Components.Pages;
public class Player
{
    public int id = 0;
    public String name = "";
    public bool isSignIn = false;

    public Player(){}
    public Player(int id0, String name0)
    {
        id = id0;
        name = name0;
    }
    public override string ToString()
   {
      return base.ToString() + $":id = {id}, name = {name}";
   }


}
