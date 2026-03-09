using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Unity.Netcode;

// CAN EDIT MEANS I THINK IT CAN BE EDITED
public class GridManager : NetworkBehaviour

{
    // these will be the spaces that are in the game where the pieces can slot into, should be 7x6 or 42 in total for the amount of pieces that can be played
    public Image[] spaces;

    // these will be the buttons that you can press that will drop the pieces, one for each column
    public Button[] dropButtons;

    // used to display whos turn it is between the players
    public TMP_Text turnText;

    // colors that are gonna be used, white for the space to represent nothing, and red and yellow to match game pieces
    public Color spaceColor = Color.white;
    public Color redSide = Color.red;
    public Color yellowSide = Color.yellow;

    // buttons meant for host and client to either host or join the game
    public Button hostButton;
    public Button clientButton;

    // board thats gonna be used
    private int[,] board = new int[6,7];

    // tracks whose turn it is between players, 1 red 2 yellow
    private int curPlayer = 1;

    // keeps track of game state, f = still playing t = finished
    private bool gameOver = false;

    // holds whos who (1 = you, red 2 = yellow, opponent)
    private int playerNumber = 0;

    // holds whether or not network is ready
    private bool networkCheck = false;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        // runs for each column
        for(int i = 0; i < 7; i++)
        {
            // makes it so that each button  has the correct value
            int col = i;
            
            // makes it so that depending on which column you click to drop the piece, it will call the droppiece function on that column
            dropButtons[i].onClick.AddListener(() => dropPiece(col));
        }
        // moves to the next players turn once they drop a piece into a column
        updateTurnText();

        // after you clicking button does this
        hostButton.onClick.AddListener(() =>
        {
            // start the player as the host
            NetworkManager.Singleton.StartHost();
            playerNumber = 1;
            networkCheck = true;
            // hide both the client and host buttons by turning them off, no reason to see them once youve chosen
            hostButton.gameObject.SetActive(false);
            clientButton.gameObject.SetActive(false);
            
        });

        // if you click client button
        clientButton.onClick.AddListener(() =>
        {
            // starts now as a client instead of the host
            NetworkManager.Singleton.StartClient();
            playerNumber = 2;
            networkCheck = true;

            // hide buttons again since you clicked it already
            hostButton.gameObject.SetActive(false);
            clientButton.gameObject.SetActive(false);
        });

        NetworkManager.Singleton.OnClientConnectedCallback += (clientId) =>
{
    if (IsServer)
    {
        networkCheck = true;
    }
};

     
    }

    // Update is called once per frame
    void Update()
    {
       
    }


    // function that drops the piece in the specified column that the player chose
    void dropPiece(int col)
    {
        // makes sure that this only runs when the game is not over, would not want it dropping pieces when someone already won
        // editting this now so can run with client server not just local, now need to check if network is ready, if not then dont do funcrion
        if(gameOver || !networkCheck)
        {
            return;
        }
        
        // added with multiplayer, will only let you drop a piece if its actually your turn
        if(curPlayer != playerNumber)
        {
            return;
        }

        dropPieceServerRpc(col);

    }

    // new function for server
    [Rpc(SendTo.Server)]

    // function that drops the piece in the specified column that the player chose
    void dropPieceServerRpc(int col)
    {
        

        // checks starting from the bottom row to the top since your pieces will always go to the bottom row unless it is taken
        for(int row = 5; row >= 0; row--)
        {
            // if the palce your piece is going to is empty, let it go there, if not then keep iterating through the rows to find the next open spot
            if (board[row, col] == 0)
            {
                // make it the current players spot
                board[row, col] = curPlayer;

                // update board based off of what was dropped
                updateBoardClientRpc(row, col, curPlayer);

                // if the piece that you dropped resulted in a win stop the game
                if(checkWin(row, col))
                {
                    gameOver = true;
                    winnerClientRpc(curPlayer);
                    return;
                }

                // check if its a tie (no more spaces to take) and if so declare a draw
                if(tieGameCheck())
                {
                    gameOver = true;
                    tieClientRpc();
                    return;
                }
                
                // after all the checks and the piece is dropped, switch to the new player
                if(curPlayer == 1)
                {
                    curPlayer = 2;
                }
                else
                {
                    curPlayer = 1;
                }

                // update whos turn it is and stops function after one piece is placed and all checks pass
                updateTurnClientRpc(curPlayer);

                return;
            }
        }
    }

    [Rpc(SendTo.ClientsAndHost)]

    void updateBoardClientRpc(int row, int col, int player)
    {
        

        // make it the current players spot
         board[row, col] = player;


        // assigns the row and column position to a specific number so that you can turn that number into the color of the player who chose that position
        int spaceIndicator = row * 7 + col;


        // make red or yellow depending on player
        if(player == 1)
        {
            spaces[spaceIndicator].color = redSide;
        }
        else
        {
            spaces[spaceIndicator].color = yellowSide;
        }

    }

    [Rpc(SendTo.ClientsAndHost)]

    // if the piece that you dropped resulted in a win stop the game
    void winnerClientRpc(int player)
    {
        gameOver = true;
                  
        // depending on who the current player is (1 red 2 yellow), say that that player won
        if(player == 1)
            {
                turnText.text = "Red Wins";
            }
        else
            {
                turnText.text = "Yellow Wins";
            }

        
    }

    [Rpc(SendTo.ClientsAndHost)]

    // used if its a draw, stop the game and turn text to draw
    void tieClientRpc()
    {
        gameOver = true;
        turnText.text = "Draw";
    }

    

    [Rpc(SendTo.ClientsAndHost)]

    // used to update whos turn it is and updates text to reflect it
    void updateTurnClientRpc(int player)
    {
        curPlayer = player;
        updateTurnText();
    }



    // this function will update whos turn it is where 1 = red and 2 = yellow
    void updateTurnText()
    {
        if(curPlayer == 1)
        {
            turnText.text = "Red's Turn";
        }
        else
        {
            turnText.text = "Yellow's Turn";
        }

    }


    bool tieGameCheck()
    {
        // check the top row of every column, if any of them are empty then its not a tie since there are still spots open
        for(int col = 0; col < 7; col++)
        {
            // CAN EDIT
            if(board[0, col] == 0)
            {
                return false;
            }
            
        }

        // everything is filled and no win conditioned triggered, show tie
        return true;


    }

    // can either get win vertically, horizontally, or diagonaly left or right
    bool checkWin(int row, int col)
    {
        // checks which player owns this to check spots around it later for a win
        int playerSpot = board[row,col];

        // these are the directions you can go that can lead to a win, checks horizontall left and right, vertically up and down, and all ways diaganollt   
        int[][] winDirections = new int[][]
        {
            new int[] {0, 1},
            new int[] {1, 0},
            new int[] {1, 1},
            new int[] { 1, -1}
        };

        for(int i = 0; i < 4; i++)
        {
            // go through one direction to check if there are four matching from the winDirections
            int[] direction = winDirections[i];

            // check how many are matching within that direction, but piece you placed already counts as one
            int count = 1;

            // checks spaces in the direction forwards, and if 3 are found you win
            for(int j = 1; j < 4; j++)
            {
                // this will check the pieces next to your piece depending on the direction your checking (will only check forwards)
                // ex) if your checking horizontal, row will always stay the same since its {0,1} but column will always add 1 and i will continue to move it forward to check if these pieces match
                int rowCheck = row + direction[0] * j;
                int colCheck = col + direction[1] * j;

                // this has to check whether or not the piece found is within the grid so its not out of bounds and that it matches the players piece
                if(rowCheck >= 0 && rowCheck < 6 && colCheck >= 0 && colCheck < 7 && board[rowCheck, colCheck] == playerSpot)
                {
                    count++;
                }
                // check a new direction since not enough for a win
                else
                {
                    break;
                }
            }

            // basically same way and check as the other one but checks backwards this time
            for(int j = 1; j < 4; j++)
            {
                
                // use minus now to check backwards
                int rowCheck = row - direction[0] * j;
                int colCheck = col - direction[1] * j;

                
                if(rowCheck >= 0 && rowCheck < 6 && colCheck >= 0 && colCheck < 7 && board[rowCheck, colCheck] == playerSpot)
                {
                    count++;
                }
                else
                {
                    break;
                }
            }

            // if there are four or more pieces in that direction return a win
            if(count >= 4)
            {
                return true;
            }
        }
        
        // else return false
        return false;


    }

    


}
