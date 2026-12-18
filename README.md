# Financial Balance

A Windows Forms double-entry bookkeeping application for tracking personal assets, liabilities,
income and expenses across multiple currencies. Transactions are entered daily as balanced
debit/credit vouchers, rolled into monthly buckets, and reported as a balance sheet, a yearly
summary, and a per-account trend chart.

Built with C# on .NET Framework 4.8 against a password-protected Microsoft Access (Jet) database.

---

## Table of contents

- [How it works](#how-it-works)
- [Screens](#screens)
- [Data model](#data-model)
- [Posting rules](#posting-rules)
- [Conventions](#conventions)
- [Multi-currency handling](#multi-currency-handling)
- [Project layout](#project-layout)
- [Building and running](#building-and-running)
- [Configuration](#configuration)
- [Implementation notes](#implementation-notes)

---

## How it works

Money moves through the system in three stages: **entry**, **accumulation**, and **closing**.

```mermaid
flowchart TD
    subgraph entry["1 · Entry"]
        DI["Daily Input<br/><i>up to 5 debit + 5 credit lines</i>"]
        CHK{"Debits = Credits?"}
        DI --> CHK
        CHK -- "no" --> REJ["Rejected"]
    end

    subgraph accum["2 · Accumulation"]
        DT[("TblDailyTrans<br/><i>every line, append-only</i>")]
        AS[("TblAsset<br/><i>running balance</i>")]
        LI[("TblLiability<br/><i>running balance</i>")]
        MT[("TblMonthlyTrans<br/><i>month buckets</i>")]
    end

    subgraph close["3 · Closing"]
        MC["Monthly Closing"]
    end

    subgraph report["4 · Reporting"]
        MI["Monthly Inquiry<br/><i>balance sheet</i>"]
        YS["Yearly Summary"]
        YT["Yearly Statistic<br/><i>chart</i>"]
        YG["Yearly Summary Graph<br/><i>chart</i>"]
    end

    CHK -- "yes" --> DT
    CHK -- "type 1 (Asset)" --> AS
    CHK -- "type 2 (Liability)" --> LI
    CHK -- "type 3/4 (Income/Expense)" --> MT

    AS -- "snapshot" --> MC
    LI -- "snapshot" --> MC
    MC -- "writes A/L rows" --> MT

    MT --> MI
    MT --> YS
    MT --> YT
    MT --> YG
```

The key asymmetry: **income and expense accumulate into `TblMonthlyTrans` continuously** as you
enter transactions, whereas **asset and liability rows are written into `TblMonthlyTrans` only when
you run a monthly closing**. Assets and liabilities live as running balances (a *stock*) that the
closing snapshots; income and expense are *flows* bucketed by month as they happen.

Closing a month is idempotent — it deletes existing `A`/`L` rows for that month before re-inserting
them, so you can safely re-close.

---

## Screens

Every form is a full-screen window that hides its predecessor; there is no MDI container. The
`Administration` menu is reachable from `Main_Form`, and each setup form carries a menu strip
letting you hop directly between the other setup forms.

Related pages are collected into submenus rather than sitting flat:

| Menu | Submenu | Contains |
| --- | --- | --- |
| `Process` | **ETF/Stock** | ETF/Stock Price, ETF/Stock Investment, ETF/Stock Purchase, ETF/Stock Sale, ETF/Stock Distribution/Dividend, ETF/Stock Cost Base Adjustment, ETF/Stock Tax Deductable Interest, ETF/Stock Financial Year Reconciliation |
| `Inquiry` | **ETF/Stock** | ETF/Stock Portfolio Summary, ETF/Stock Portfolio Diversification, ETF/Stock Portfolio Top Holdings, ETF/Stock Dividend History, ETF/Stock Dividend History Calendar, ETF/Stock Price Chart, ETF/Stock Financial Year Historical, ETF/Stock Ticker Historical Data, ETF/Stock Investment Plan, ETF/Stock Investment Plan Top Holdings, ETF/Stock Investment Plan by Amount, ETF/Stock Forecast Dividend Calendar, ETF/Stock Forecast Dividend Allocation |
| `Inquiry` | **Yearly** | Yearly Statistic, Yearly Summary, Yearly Summary Graph |
| `Administration` | **Currency** | Currency Setup, Currency Rate Setup |
| `Administration` | **ETF/Stock** | ETF/Stock Suffix Setup, ETF/Stock Setup, ETF/Stock Portfolio Code Setup, ETF/Stock Diversification Type Setup, ETF/Stock Diversification Setup, ETF/Stock Diversification Allocation, ETF/Stock Investment Plan Setup |
| `Process` | **Property** | Property Setup, Property Purchase, Property Sale, Property Rental Income, Property Rental Bank Expense, Property Rental Expense |
| `Inquiry` | **Property** | Property Summary |
| `Administration` | **Property** | State Setup, Property Rental Expense Type Setup |
| `Administration` | **Tax** | Tax Allocation Setup |
| `Administration` | **Super** | Super Fund Setup, Super Setup |

`Process` also carries **Super** as a single entry of its own, after the ETF/Stock submenu —
one page rather than a group. `Inquiry` opens with **Monthly Inquiry** and closes with **Super
Balance & Historical Data**, both single entries of their own, with the Yearly, ETF/Stock and
Property submenus in between. `Calculator` holds all five of its pages — **Compound
Interest Calculator**, **Dividend Snowball Calculator**, **Tax Deductable Interest
Calculator**, **Before Tax Interest Calculator** and **Superannuation Calculator** —
directly, with no submenu between.

**Yearly** is the newest of these groups, and began as the smallest reason to make one: two
pages, both already named *Yearly something*, that were sitting flat between Monthly Inquiry
and the ETF/Stock submenu. Grouping them costs a keystroke and buys the menu back the shape
the rest of it has — a run of submenus with a single entry at either end — and it is the same
move that keeps a bar from silently dropping what will not fit, applied one level down where
there is no such risk but the same argument about what is easy to read. Both pages kept their
captions, their access keys and their handlers; only the level they sat at changed.

[Yearly summary graph](#yearly-summary-graph) landed in it immediately afterwards, which is
the argument for the group made twice: flat, `Inquiry` would now be seven entries deep instead
of five, three of them beginning *Yearly*.

The same grouping applies to each form's own menu strip, not just `Main_Form`. Because a form
never lists itself, a submenu can hold one fewer entry there — from `Setup_Curr` the **Currency**
submenu offers only Currency Rate Setup, and it disappears to a single child rather than being
flattened, so the layout stays the same everywhere.

```mermaid
flowchart LR
    MAIN["Main_Form<br/><i>splash + menu</i>"]

    MAIN --> DI["Daily_Input"]
    MAIN --> MC["Monthly_Closing"]
    MAIN --> PETFG{{"ETF/Stock"}}
    PETFG --> ETP["ETF_Stocks_Price"]
    PETFG --> ETI["ETF_Stocks_Investment"]
    PETFG --> ETB["ETF_Stocks_Purchase"]
    PETFG --> ETS["ETF_Stocks_Sale"]
    PETFG --> ETD["ETF_Stocks_Distribution"]
    PETFG --> ECB["ETF_Stocks_Cost_Base_Adjustment"]
    PETFG --> ETI2["ETF_Stocks_Tax_Interest"]
    PETFG --> ETR["ETF_Stocks_FY_Reconciliation"]
    MAIN --> PPROPG{{"Property"}}
    PPROPG --> SPROP["Setup_Property"]
    PPROPG --> PPUR["Property_Purchase"]
    PPROPG --> PSAL["Property_Sale"]
    PPROPG --> PRI["Property_Rental_Income"]
    PPROPG --> PRBE["Property_Rental_Bank_Expense"]
    PPROPG --> PRE["Property_Rental_Expense"]
    MAIN --> SFYP["Super_Financial_Year"]
    MAIN --> MI["Monthly_Inquiry"]
    MAIN --> YEARG{{"Yearly"}}
    YEARG --> YT["Yearly_Statistic"]
    YEARG --> YS["Yearly_Summary"]
    YEARG --> YSG["Yearly_Summary_Graph"]
    MAIN --> PORTG{{"ETF/Stock"}}
    PORTG --> PSUM["ETF_Stocks_Portfolio_Summary"]
    PORTG --> PDIV["ETF_Stocks_Portfolio_Diversification"]
    PORTG --> PPTH["ETF_Stocks_Portfolio_Top_Holdings"]
    PORTG --> PDVH["ETF_Stocks_Dividend_History"]
    PORTG --> PDHC["ETF_Stocks_Dividend_History_Calendar"]
    PORTG --> PPCH["ETF_Stocks_Price_Chart"]
    PORTG --> PFYH["ETF_Stocks_FY_Historical"]
    PORTG --> PTHD["ETF_Stocks_Ticker_Historical_Data"]
    PORTG --> PIVP["ETF_Stocks_Investment_Plan"]
    PORTG --> PIVT["ETF_Stocks_Investment_Plan_Top_Holdings"]
    PORTG --> PIVA["ETF_Stocks_Investment_Plan_By_Amount"]
    PORTG --> PFDC["ETF_Stocks_Forecast_Dividend_Calendar"]
    PORTG --> PFDA["ETF_Stocks_Forecast_Dividend_Allocation"]
    MAIN --> IPROPG{{"Property"}}
    IPROPG --> PSMY["Property_Summary"]
    MAIN --> SBH["Super_Balance_Historical"]
    MAIN --> CIC["Compound_Interest_Calculator"]
    MAIN --> DSC["Dividend_Snowball_Calculator"]
    MAIN --> TDI["Tax_Deductable_Interest_Calculator"]
    MAIN --> BTI["Before_Tax_Interest_Calculator"]
    MAIN --> SUC["Superannuation_Calculator"]

    MAIN --> ADMIN{{"Administration"}}
    ADMIN --> SATR["Setup_Acct_Type_Ref"]
    ADMIN --> SAR["Setup_Acct_Ref"]
    ADMIN --> CURG{{"Currency"}}
    CURG --> SC["Setup_Curr"]
    CURG --> SCR["Setup_Curr_Rate"]
    ADMIN --> SAP["Setup_Activa_Passiva"]
    ADMIN --> SFY["Setup_Financial_Year"]
    ADMIN --> SIV["Setup_Interval"]
    ADMIN --> ETFG{{"ETF/Stock"}}
    ETFG --> SES["Setup_ETF_Stocks_Suffix"]
    ETFG --> SET["Setup_ETF_Stocks"]
    ETFG --> SEF["Setup_ETF_Stocks_Flag"]
    ETFG --> SDT["Setup_ETF_Stocks_Div_Type"]
    ETFG --> SDV["Setup_ETF_Stocks_Div"]
    ETFG --> SDA["Setup_ETF_Stocks_Div_Alloc"]
    ETFG --> SIP["Setup_ETF_Stocks_Investment_Plan"]
    ADMIN --> PROPG{{"Property"}}
    PROPG --> SST["Setup_State"]
    PROPG --> SPRET["Setup_Property_Rental_Expense_Type"]
    ADMIN --> TAXG{{"Tax"}}
    TAXG --> STA["Setup_Tax_Allocation"]
    ADMIN --> SUPG{{"Super"}}
    SUPG --> SSF["Setup_Super_Fund"]
    SUPG --> SSU["Setup_Super"]

    DI <--> MC
    MC <--> ETB
    ETB <--> ETS
    ETS <--> ETP
    ETP <--> ETI

    SATR <--> SAR
    SAR <--> SC
    SC <--> SCR
    SCR <--> SAP
    SAP <--> SES
    SES <--> SET
    SET <--> SEF
```

| Form | Purpose |
| --- | --- |
| `Main_Form` | Splash screen with an animated marquee, clock, version label. Enables the transaction menus only once `TblAcctRef` has at least one row. |
| `Daily_Input` | Enter, amend or delete a dated voucher. Up to 5 debit and 5 credit lines; refuses to save unless the two sides balance. |
| `Monthly_Closing` | Snapshots `TblAsset` and `TblLiability` into `TblMonthlyTrans` for a chosen month. Defaults to the month after the last close. |
| `ETF_Stocks_Purchase` | Add / update / delete ETF and stock **buys** for one date, including lots that came free and why. |
| `ETF_Stocks_Sale` | Add / update / delete ETF and stock **sells** for one date. A sale is built against the purchase lots it draws from, which it then settles. |
| `ETF_Stocks_Price` | Daily closing price per ticker. Entered by hand, or fetched for any ticker that is set up — from the ASX for its own listings and from Yahoo Finance for the rest. |
| `ETF_Stocks_Investment` | Cash paid into and taken out of each portfolio, main portfolios listed first. Every movement is kept; the portfolio's running `Cash` moves with it. `Cash`, `Cash in USD` and `Investment_Amount` can be corrected by hand. |
| `ETF_Stocks_Distribution` | Shown as **ETF/Stock Distribution/Dividend**. Distributions and dividends paid per ticker per portfolio, with the units they were paid on, the tax withheld, and the amount in AUD. |
| `ETF_Stocks_Cost_Base_Adjustment` | Shown as **ETF/Stock Cost Base Adjustment**. Records a per-year adjustment to a holding's cost base, and can spread it across the purchase lots that year rests on. |
| `ETF_Stocks_Tax_Interest` | Shown as **ETF/Stock Tax Deductable Interest**. What the borrowing behind the portfolio cost, month by month, with a financial year filter, the total for whichever year is showing, what the deduction on it is worth, and what it therefore really cost. Add, update and delete, one figure per month. |
| `ETF_Stocks_FY_Reconciliation` | Shown as **ETF/Stock Financial Year Reconciliation**. One financial year's result per portfolio, with an entry section that defaults every figure from the rest of the database. |
| `Super_Financial_Year` | Shown as **Super**. One financial year's result per super account — what went in, what the fund returned, what it cost, and what came out at the end. |
| `Super_Balance_Historical` | Shown as **Super Balance & Historical Data**. Read-only, in two parts: where every super account stands, then one account's full year-by-year history. |
| `Monthly_Inquiry` | Balance sheet for one month: assets (split current / non-current), liabilities, income, expense, and net worth, in IDR and AUD. |
| `Yearly_Summary` | Full-year income, expense, asset and liability breakdown with totals. Exports every year at once — see [Yearly summary](#yearly-summary). |
| `Yearly_Statistic` | Ten-year trend for any Asset, Liability, Income or Expense account — or a whole category — drawn with `System.Windows.Forms.DataVisualization` charting. |
| `Yearly_Summary_Graph` | Asset, Liability, Income and Expense as four lines over time — ten years, or one year month by month — each point the total the other two pages already show for that period. Reads five tables and writes nothing. See [Yearly summary graph](#yearly-summary-graph). |
| `ETF_Stocks_Portfolio_Summary` | Unsold holdings for a chosen portfolio, optionally main portfolios only — summarised per ticker, or drilled into one ticker's individual purchases. Every amount is converted to Australian Dollar. |
| `ETF_Stocks_Portfolio_Diversification` | The same holdings re-cut as one pie chart per diversification type. |
| `ETF_Stocks_Portfolio_Top_Holdings` | Shown as **ETF/Stock Portfolio Top Holdings**. The current portfolio's holdings, worked out as Portfolio Summary works them out, with the same **Portfolio**, **Main Only** and **Full Ticker** filters. **Get Top 10 Holdings** looks each holding through to the companies it owns and shows the ten largest, each as a percentage and in AUD: of the whole portfolio on `All`, or of the chosen ticker alone. Exports to Excel. Writes nothing. See [Portfolio top holdings](#portfolio-top-holdings). |
| `ETF_Stocks_Dividend_History` | What the holdings have paid — summarised per ticker, or every payment for one ticker, optionally within one financial year. Every amount is converted to Australian Dollar. Exports to Excel. |
| `ETF_Stocks_Dividend_History_Calendar` | Shown as **ETF/Stock Dividend History Calendar**. What the portfolio was actually paid, month by month, over the last twelve months or one financial year chosen in a **Period** dropdown — the backward-looking twin of the forecast calendar, with the same **Portfolio** dropdown and **Main Only** checkbox, a yield per ticker in the table, and a Grand Total Investment and Yield under the grid. Every amount is converted to Australian Dollar. Exports to Excel and to Google Drive. Reads `TblETFStocksDistributionDividend`, `TblETFStocksPurchase`, `TblETFStocksSale`, `TblFinancialYear` and the currency tables, and writes nothing. See [Dividend history calendar](#dividend-history-calendar). |
| `ETF_Stocks_Price_Chart` | One ticker's recorded price drawn as a line over time, at most eight points wide, optionally narrowed to one financial year. |
| `ETF_Stocks_FY_Historical` | Shown as **ETF/Stock Financial Year Historical**. Read-only view of one financial year's stored reconciliation rows, with fourteen totals across the selection and an Excel export. |
| `ETF_Stocks_Ticker_Historical_Data` | Shown as **ETF/Stock Ticker Historical Data**. Everything on record for one ticker — every purchase, every sale and every distribution or dividend, each in its own table with totals underneath, and its latest price beside the average cost — optionally narrowed to one portfolio and one financial year. Amounts are shown in the ticker's own currency, unconverted. Reads four ETF/stock tables and writes nothing. See [Ticker historical data](#ticker-historical-data). |
| `ETF_Stocks_Investment_Plan_By_Amount` | Shown as **ETF/Stock Investment Plan by Amount**. Type an amount against each ticker and see what mix that money buys: the share each takes, the total, and the same three diversification pies. Reads `TblETFStocks` and the diversification tables, and writes nothing. |
| `ETF_Stocks_Forecast_Dividend_Calendar` | Shown as **ETF/Stock Forecast Dividend Calendar**. What the current portfolio is due to pay, month by month, for the next twelve months — worked out from what each holding is worth today and the yield and interval on record, and placed by its payment history. Each holding is shown in its own currency, with its Total (AUD) and every total in Australian Dollar. Exports to Excel and to Google Drive. Reads five ETF/stock tables and writes nothing. |
| `ETF_Stocks_Forecast_Dividend_Allocation` | Shown as **ETF/Stock Forecast Dividend Allocation**. Build a list of tickers and amounts, and see what that money would pay: each ticker's yield, its yearly distribution and its share of the whole, with the totals per year, per month and as one yield. Reads `TblETFStocks` and writes nothing. |
| `ETF_Stocks_Investment_Plan` | Shown as **ETF/Stock Investment Plan**. Applies an investment plan to an amount of money: what each ticker's share comes to, the same three diversification pies, and an Excel export. |
| `ETF_Stocks_Investment_Plan_Top_Holdings` | Shown as **ETF/Stock Investment Plan Top Holdings**. Chooses a plan, shows its **Full Ticker** and **Allocation** table, and on **Get Top 10 Holding** looks each ticker up on Yahoo Finance, falling back to Vanguard's own site for a Vanguard ETF Yahoo has no holdings for, to show the ten companies the plan holds most of, through its funds. A ticker can be looked through another fund set as its Look-Through Ticker in ETF/Stock Setup. Exports to Excel. Reads the plan tables and `TblETFStocks`, and writes nothing. See [Investment plan top holdings](#investment-plan-top-holdings). |
| `Compound_Interest_Calculator` | Shown as **Compound Interest Calculator**. Works out what savings grow to, with a year-by-year chart and table. Reads and writes nothing. |
| `Dividend_Snowball_Calculator` | Shown as **Dividend Snowball Calculator**. Projects a dividend income stream year by year — contributions, a growing yield, reinvestment — and how long a target income takes to reach. Reads and writes nothing. |
| `Tax_Deductable_Interest_Calculator` | Shown as **Tax Deductable Interest Calculator**. Splits an interest *rate* into bands, taxes each at its own rate, and says what rate is left. Percentages throughout, no money. Reads `TblTaxAllocation` and writes nothing. |
| `Before_Tax_Interest_Calculator` | Shown as **Before Tax Interest Calculator**. The same question as the one above, asked backwards: given the rate left after tax and how it is taxed, what rate has to be earned. Reads `TblTaxAllocation` and writes nothing. |
| `Superannuation_Calculator` | Shown as **Superannuation Calculator**. What will be in super at retirement, in today's dollars — sixteen inputs, six figures that reconcile to the answer, a year-by-year table and a chart. Modelled on the MoneySmart calculator. Reads and writes nothing. See [the superannuation calculator](#the-superannuation-calculator). |
| `Setup_Acct_Type_Ref` | Maintains the four account types. |
| `Setup_Acct_Ref` | Chart of accounts — code, name, type, currency, display order, current-asset flag. |
| `Setup_Curr` | Currency codes and names. |
| `Setup_Curr_Rate` | Dated exchange rates, typed in or fetched from Yahoo Finance one currency at a time or all at once — see [Currency Rate Setup](#currency-rate-setup). |
| `Setup_Activa_Passiva` | Shown as **Asset Liability Setup**. Directly set the opening/running balance of an asset or liability account. |
| `Setup_Financial_Year` | Shown as **Financial Year Setup**. Names a financial year and the dates it runs between. |
| `Setup_Interval` | Shown as **Interval Setup**. Maintains the intervals a distribution or dividend can be paid at. |
| `Setup_ETF_Stocks_Suffix` | Maintains the list of ETF/stock exchange suffixes. |
| `Setup_ETF_Stocks` | Maintains ETF/stock tickers, with the yield each pays, how often, and the expense ratio it charges. The yield can be fetched from Yahoo Finance, one ticker at a time or every flagged ticker at once; the expense ratio is fetched for every ticker at once, from the ASX for ASX tickers and from Yahoo Finance for the rest. `Full_Ticker` is derived, not typed. |
| `Setup_ETF_Stocks_Flag` | Shown as **ETF/Stock Portfolio Code Setup**. Maintains portfolio codes, descriptions and the `Is_Main` marker. |
| `Setup_ETF_Stocks_Div_Type` | Maintains the diversification types — the categories a holding can be classified along. |
| `Setup_ETF_Stocks_Div` | Maintains the values within each type. |
| `Setup_ETF_Stocks_Div_Alloc` | Splits a ticker across one diversification type's values. Refuses to save unless the type totals 100. |
| `Setup_ETF_Stocks_Investment_Plan` | Shown as **ETF/Stock Investment Plan Setup**. Named investment plans, the percentage of each that a ticker is meant to take, and the diversification splits that implies. |
| `Property_Summary` | Shown as **Property Summary**. Read-only. One property at a time: what it is, what it cost to buy, and — once it has been sold — what it fetched and what that came to as a profit or a loss. |
| `Property_Rental_Expense` | Shown as **Property Rental Expense**. What one property cost to hold, expense by expense - rates, insurance and the rest, each with the date it was paid. Add, update and delete. |
| `Property_Rental_Bank_Expense` | Shown as **Property Rental Bank Expense**. What the borrowing behind one property cost - interest, bank fee, and what the two came to. Add, update and delete, as many records a month as the bank made charges. |
| `Property_Rental_Income` | Shown as **Property Rental Income**. One property at a time: what it let for each month, what that month cost, and what was left. Add, update and delete, one record per property per month. |
| `Property_Sale` | Shown as **Property Sale**. What one property fetched when it was sold — price, and the costs of selling. One record per property. |
| `Property_Purchase` | Shown as **Property Purchase**. What one property cost to buy — price, stamp duty and the costs around it, the deposit and the loan it started with. One record per property. |
| `Setup_Property` | Shown as **Property Setup**. Maintains the properties — name and address. What happened to each one lives on its purchase and sale records. |
| `Setup_Property_Rental_Expense_Type` | Shown as **Property Rental Expense Type Setup**. Maintains the kinds of rental expense a property can carry - insurance, rates, and the rest. One field, the name, which is also what identifies the row. |
| `Setup_Tax_Allocation` | Shown as **Tax Allocation Setup**. Maintains `TblTaxAllocation`: a tax rate and the share of interest taxed at it. |
| `Setup_State` | Shown as **State Setup**. Maintains the Australian states and territories — a three-character code and its full name. |
| `Setup_Super_Fund` | Shown as **Super Fund Setup**. Maintains the list of super funds. |
| `Setup_Super` | Shown as **Super Setup**. Maintains super accounts — a code, a name and the fund each belongs to. |

---

## Data model

Thirty-seven tables. **No foreign keys or relationships are defined in the database** — the links below are
conventions the application enforces in code, not constraints Access enforces for you.

```mermaid
erDiagram
    TblAcctTypeRef  ||--o{ TblAcctRef      : "classifies"
    TblCurrCode     ||--o{ TblAcctRef      : "denominates"
    TblCurrCode     ||--o{ TblCurrRate     : "priced by"
    TblAcctRef      ||--o{ TblDailyTrans   : "posted to"
    TblAcctRef      ||--o| TblAsset        : "balance of (type 1)"
    TblAcctRef      ||--o| TblLiability    : "balance of (type 2)"
    TblAcctRef      ||--o{ TblMonthlyTrans : "bucketed by"
    TblETFStocksExchangeSuffix ||--o{ TblETFStocks : "suffixes"
    TblInterval     ||--o{ TblETFStocks     : "paid how often"
    TblETFStocks    ||--o{ TblETFStocksPurchase : "bought"
    TblETFStocks    ||--o{ TblETFStocksSale : "sold"
    TblCurrCode     ||--o{ TblETFStocksPurchase : "denominates"
    TblCurrCode     ||--o{ TblETFStocksSale : "denominates"
    TblETFStocks    ||--o{ TblETFStocksPrice : "priced by"
    TblETFStocksPortfolioCode ||--o{ TblETFStocksPurchase : "codes"
    TblETFStocksPortfolioCode ||--o{ TblETFStocksSale : "codes"
    TblETFStocksPortfolioCode ||--o{ TblETFStocksDistributionDividend : "codes"
    TblETFStocksPortfolioCode ||--o{ TblETFStocksFinancialYear : "codes"
    TblFinancialYear ||--o{ TblETFStocksFinancialYear : "covers"
    TblETFStocks    ||--o{ TblETFStocksDistributionDividend : "pays"
    TblCurrCode     ||--o{ TblETFStocksDistributionDividend : "denominates"
    TblETFStocksPortfolioCode ||--o| TblETFStocksPortfolio : "describes"
    TblETFStocksPortfolioCode ||--o{ TblETFStocksPortfolioInvestment : "codes"
    TblETFStocksPortfolio ||--o{ TblETFStocksPortfolioInvestment : "moved by"
    TblCurrCode     ||--o{ TblETFStocksPortfolio : "denominates"
    TblETFStocksDiversificationType ||--o{ TblETFStocksDiversification : "groups"
    TblETFStocksDiversification ||--o{ TblETFStocksDiversificationAllocation : "allocated by"
    TblETFStocksInvestmentPlan ||--o{ TblETFStocksInvestmentPlanAllocation : "allocates"
    TblETFStocks    ||--o{ TblETFStocksInvestmentPlanAllocation : "targeted by"
    TblSuperFund    ||--o{ TblSuper : "holds"
    TblSuper        ||--o{ TblSuperFinancialYear : "reported by"
    TblFinancialYear ||--o{ TblSuperFinancialYear : "covers"
    TblCurrCode     ||--o{ TblSuperFinancialYear : "denominates"
    TblETFStocks ||--o{ TblETFStocksDiversificationAllocation : "split across"
    TblState        ||--o{ TblProperty : "locates"
    TblProperty     ||--o| TblPropertyPurchase : "was bought for"
    TblProperty     ||--o| TblPropertySale : "was sold for"
    TblProperty     ||--o{ TblPropertyRentalIncome : "is let, month by month"
    TblProperty     ||--o{ TblPropertyRentalBankExpense : "is borrowed against"
    TblProperty     ||--o{ TblPropertyRentalExpense : "costs money to hold"

    TblAcctTypeRef {
        text Acct_Type PK "1 char: 1-4"
        text Acct_Type_Name
    }
    TblAcctRef {
        text Acct_Code PK "5 chars"
        text Acct_Name
        text Acct_Type FK
        text Curr_Code FK
        int  Acct_Order "display order"
        bool Current_Asset "splits current vs non-current"
    }
    TblCurrCode {
        text Curr_Code PK "3 chars"
        text Curr_Name
    }
    TblCurrRate {
        text    Curr_Date PK "yyyyMMdd"
        text    Curr_Code PK
        decimal Curr_Rate "IDR per unit"
    }
    TblDailyTrans {
        text    Trans_Date PK "yyyyMMdd"
        text    Trans_Seq PK "3 chars"
        text    Trans_Type PK "D or C"
        text    Acct_Code PK
        decimal Balance_Curr "account currency"
        decimal Rate
        decimal Balance "Balance_Curr x Rate"
    }
    TblAsset {
        text    Acct_Code PK
        decimal Balance "running, account currency"
    }
    TblLiability {
        text    Acct_Code PK
        decimal Balance "running, account currency"
    }
    TblMonthlyTrans {
        text    Trans_Month PK "yyyyMM"
        text    Acct_Code PK
        decimal Balance "account currency"
    }
    TblETFStocksExchangeSuffix {
        text Suffix PK "10 chars"
    }
    TblETFStocks {
        text Ticker "20 chars"
        text Exchange_Suffix "from the suffix list"
        text Full_Ticker PK "derived, never typed"
        decimal Distribution_Dividend_Yield "2 dp, a percentage"
        text Distribution_Dividend_Interval "20 chars, from TblInterval, may be blank"
        decimal Expense_Ratio "2 dp, a percentage"
        text Look_Through_Ticker "31 chars, may be blank"
    }
    TblInterval {
        text Name PK "20 chars"
    }
    TblETFStocksPurchase {
        text    Trans_Date "yyyyMMdd"
        text    Full_Ticker "joins TblETFStocks"
        text    Currency "3 chars"
        decimal Unit "4 dp"
        decimal Original_Cost_Base "2 dp, as first bought"
        decimal Cost_Base "2 dp"
        decimal Fee "2 dp"
        decimal Original_Total_Cost_Base "2 dp, as first bought"
        decimal Total_Cost_Base "2 dp"
        decimal Real_Total_Cost_Base "2 dp"
        bool    Is_Sold
        text    Portfolio_Code "from the portfolio code list"
        text    Sold_Date "yyyyMMdd, null unless sold"
        text    Sale_Id "50 chars, the sale that closed this lot"
        bool    Is_Free
        text    Notes "50 chars, null when nothing is written"
        bool    Is_Reinvestment
    }
    TblETFStocksSale {
        text    Trans_Date "yyyyMMdd"
        text    Sale_Id "50 chars, stamped on the sale and its lots"
        text    Full_Ticker "joins TblETFStocks"
        text    Currency "3 chars"
        decimal Unit "4 dp"
        decimal Selling_Price_Per_Unit "2 dp"
        decimal Selling_Total_Amount "2 dp"
        decimal Profit_Or_Loss_On_Paper "2 dp"
        decimal Real_Profit_Or_Loss "2 dp"
        text    Portfolio_Code "5 chars"
    }
    TblETFStocksPrice {
        text    Price_Date PK "yyyyMMdd"
        text    Full_Ticker PK "joins TblETFStocks"
        decimal Price "2 dp"
        text    Currency "3 chars"
    }
    TblETFStocksPortfolioCode {
        text Portfolio_Code PK "5 chars"
        text Description "50 chars"
        bool Is_Main
    }
    TblETFStocksInvestmentPlan {
        text    Name "50 chars, the plan's name"
    }
    TblETFStocksInvestmentPlanAllocation {
        text    Investment_Plan_Name "50 chars, names TblETFStocksInvestmentPlan.Name"
        text    Full_Ticker "31 chars, joins TblETFStocks"
        decimal Allocation "2 dp, a percentage"
    }
    TblSuperFund {
        text    Name "100 chars, the fund's name"
    }
    TblSuper {
        text    Super_Code "5 chars"
        text    Name "100 chars"
        text    Super_Fund_Name "100 chars, names TblSuperFund.Name"
    }
    TblSuperFinancialYear {
        text    Financial_Year "9 chars, joins TblFinancialYear"
        text    Super_Code "5 chars, joins TblSuper"
        text    Currency "3 chars"
        decimal Opening_Balance "2 dp"
        decimal Contribution "2 dp"
        decimal Transfer_In "2 dp"
        decimal Investment_Returns "2 dp"
        decimal Percentage_Investment_Returns "2 dp"
        decimal Admin_Fee "2 dp"
        decimal Insurance_Premium "2 dp"
        decimal Goverment_Tax "2 dp, spelt as the app spells it"
        decimal Goverment_Tax_Benefit "2 dp"
        decimal Investment_Profit_Or_Loss "2 dp"
        decimal Percentage_Investment_Profit_Or_Loss "2 dp"
        decimal Total_Surplus_Or_Minus "2 dp"
        decimal Percentage_Total_Surplus_Or_Minus "2 dp"
        decimal Transfer_Out "2 dp"
        decimal Ending_Balance "2 dp"
    }
    TblETFStocksCostBaseAdjustment {
        text    Financial_Year "9 chars, joins TblFinancialYear"
        text    Portfolio_Code "5 chars"
        text    Full_Ticker "joins TblETFStocks"
        text    Currency "3 chars"
        text    Adjustment_Type "+ or -"
        decimal Adjustment "2 dp, always positive"
    }
    TblETFStocksFinancialYear {
        text    Financial_Year "joins TblFinancialYear"
        text    Portfolio_Code "5 chars"
        text    Currency "3 chars"
        decimal Previous_Investment "2 dp"
        decimal Investment "2 dp"
        decimal Sold_Amount "2 dp"
        decimal Ending_Investment "2 dp"
        decimal On_Paper_Ending_Value "2 dp"
        decimal Unrealised_Profit_Or_Loss "2 dp"
        decimal Percentage_Unrealised_Profit_Or_Loss "2 dp"
        decimal Total_DistributionDividend "2 dp"
        decimal Total_DistributionDividend_Yield "2 dp"
        decimal Total_DistributionDividend_Reinvested "2 dp"
        decimal Total_DistributionDividend_Not_Reinvested "2 dp"
        decimal Capital_Gains "2 dp"
        decimal Real_Capital_Gains "2 dp"
        decimal Investment_Loan_Interest "2 dp"
        decimal Tax "2 dp"
        decimal Realised_Profit_Or_Loss "2 dp"
        decimal Percentage_Realised_Profit_Or_Loss "2 dp"
    }
    TblFinancialYear {
        text Name PK "9 chars"
        text Start_Date "yyyyMMdd"
        text End_Date "yyyyMMdd"
    }
    TblTaxAllocation {
        decimal Tax_Rate PK "2 dp, a percentage"
        decimal Allocation "2 dp, a percentage"
    }
    TblState {
        text Name PK "3 chars, the state code"
        text Long_Name "50 chars"
    }
    TblPropertyRentalExpense {
        long    Property_Id "joins TblProperty"
        text    Type "50 chars, a Name from TblPropertyRentalExpenseType"
        text    Description "100 chars"
        text    Paid_Date "yyyyMMdd"
        text    Currency "3 chars, a code from TblCurrCode"
        decimal Expense "2 dp"
    }
    TblPropertyRentalExpenseType {
        text Name "50 chars, and the only field - it identifies the row"
    }
    TblPropertyRentalBankExpense {
        long    Id PK "AutoNumber, handed out by the database"
        long    Property_Id "joins TblProperty"
        text    Month "yyyyMM"
        text    Description "50 chars"
        text    Currency "3 chars, a code from TblCurrCode"
        decimal Interest "2 dp"
        decimal Bank_Fee "2 dp"
        decimal Total_Expense "2 dp, Interest plus Bank_Fee"
    }
    TblPropertyRentalIncome {
        long    Property_Id "joins TblProperty, one row per property per month"
        text    Rental_Month "yyyyMM"
        text    Currency "3 chars, a code from TblCurrCode"
        decimal Income "2 dp"
        decimal Expense "2 dp"
        decimal Profit_Loss "2 dp, Income less Expense"
    }
    TblPropertySale {
        long    Property_Id "joins TblProperty, one row per property"
        text    Sold_Date "yyyyMMdd"
        text    Settlement_Date "yyyyMMdd, blank until it settles"
        text    Currency "3 chars, a code from TblCurrCode"
        decimal Sold_Price "2 dp"
        decimal Conveyancing_Cost "2 dp"
        decimal Sale_Agent_Cost "2 dp"
        decimal Settlement_Cost "2 dp"
        decimal Other_Cost "2 dp"
    }
    TblPropertyPurchase {
        long    Property_Id "joins TblProperty, one row per property"
        text    Purchase_Date "yyyyMMdd"
        text    Settlement_Date "yyyyMMdd, blank until it settles"
        text    Currency "3 chars, a code from TblCurrCode"
        decimal Purchase_Price "2 dp"
        decimal Stamp_Duty "2 dp"
        decimal Conveyancing_Cost "2 dp"
        decimal Building_Pest_Inspection_Cost "2 dp"
        decimal Buyers_Agent_Cost "2 dp"
        decimal Settlement_Cost "2 dp"
        decimal Other_Cost "2 dp"
        decimal Down_Payment "2 dp"
        decimal Initial_Loan "2 dp"
        decimal Percentage_Ownership "2 dp, 0 to 100"
    }
    TblProperty {
        long Property_Id PK "handed out by the page, not an AutoNumber"
        text Name "50 chars"
        text Address "150 chars"
        text Suburb "50 chars"
        text State "3 chars, a code from TblState"
        text Post_Code "4 chars"
    }
    TblETFStocksTaxDeductableInterest {
        text    Month "yyyyMM, one row per month"
        text    Currency "3 chars, a code from TblCurrCode"
        decimal Interest "2 dp"
    }
    TblETFStocksDistributionDividend {
        text    Pay_Date "yyyyMMdd"
        text    Full_Ticker "joins TblETFStocks"
        text    Portfolio_Code "5 chars"
        text    Currency "3 chars"
        decimal Entitled_Unit "4 dp"
        decimal Amount_Per_Unit "4 dp"
        decimal Total_Amount "2 dp"
        decimal Tax_Withheld "2 dp"
        decimal Total_Amount_In_AUD "2 dp"
        bool    Is_Reinvested
    }
    TblETFStocksPortfolio {
        text    Portfolio_Code PK "5 chars"
        text    Currency "3 chars"
        decimal Cash "2 dp, running balance"
        decimal Investment_Amount "2 dp"
        decimal Cash_In_USD "2 dp, running USD balance"
    }
    TblETFStocksPortfolioInvestment {
        text    Investment_Date "yyyyMMdd"
        text    Portfolio_Code "joins TblETFStocksPortfolioCode"
        text    Investment_Type "1 char: + or -"
        text    Currency "3 chars"
        decimal Amount "2 dp, always positive"
    }
    TblETFStocksDiversificationType {
        text Name PK "50 chars"
    }
    TblETFStocksDiversification {
        text Type PK "matches a Type Name"
        text Name PK "50 chars"
    }
    TblETFStocksDiversificationAllocation {
        text Full_Ticker PK "joins TblETFStocks"
        text Diversification_Type PK "50 chars"
        text Diversification_Name PK "50 chars"
        int  Percentage "whole number"
    }
```

### Reference data

`TblAcctTypeRef` is fixed at four rows:

| `Acct_Type` | Name | Code prefix |
| --- | --- | --- |
| `1` | Asset | `A` |
| `2` | Liability | `L` |
| `3` | Income | `I` |
| `4` | Expense | `E` |

`TblETFStocks.Full_Ticker` is **derived, never entered by hand**. `Setup_ETF_Stocks`
recomputes it whenever the ticker or the suffix changes:

```
Exchange_Suffix == "None"  ->  Full_Ticker = Ticker
otherwise                  ->  Full_Ticker = Ticker + "." + Exchange_Suffix
```

So suffixes are stored **without** a leading dot — `AX`, not `.AX` — since the dot is added
by the rule. `Full_Ticker` is the table's primary key.

The same table also carries what the holding **pays**: `Distribution_Dividend_Yield`, a
`DECIMAL(22,2)` read as a percentage, and `Distribution_Dividend_Interval`, the name of an
interval from `TblInterval`. The two [forecast](#forecast-dividend-allocation)
[pages](#forecast-dividend-calendar) calculate from them, and both may be left at nothing
(`0.00` and blank) for a ticker that pays neither.

And what it **costs**: `Expense_Ratio`, also a `DECIMAL(22,2)` read as a percentage — what the
fund charges each year to run it, `0.04` for 0.04 %. A share is not a fund and has none, so it
holds `0.00`. Nothing calculates from it yet. The column was added with
`ALTER TABLE TblETFStocks ADD COLUMN Expense_Ratio DECIMAL(22,2)`, so it sits last, and rows
that predate it hold `Null` until they are fetched or saved — which reads as `0.00`, the same
way an empty yield does.

And **whose holdings stand in for it**: `Look_Through_Ticker`, a `TEXT(31)` the same length as
`Full_Ticker`, normally `Null`. Only [Investment plan top holdings](#investment-plan-top-holdings)
reads it. When it is set, that page looks the holding up **through this ticker instead**. An
example is `JEPQ` for `JPEQ.AX`, the ASX fund that invests in JPMorgan's US fund: Yahoo lists
JEPQ's holdings but has none for JPEQ.AX. It is stored upper case, `Null` when blank, and never
equal to the row's own `Full_Ticker`; saving a ticker pointed at itself stores `Null`. The column
was added with `ALTER TABLE TblETFStocks ADD COLUMN Look_Through_Ticker TEXT(31)`, so it sits
after `Expense_Ratio`.

> **This is a schema change, and this build needs it.** ETF/Stock Setup and Investment Plan Top
> Holdings both name the column in a `SELECT`, so against a database without it they fail at the
> first read. An older build runs fine against a migrated database, since it never asks for the
> column. The column was added to `Sample Database/` and the two copies under `bin/`. The live
> database has to be migrated with the same `ALTER TABLE` before this build replaces the exe beside it.

#### Intervals

`TblInterval` is a single `Name` of up to 20 characters, maintained by
[Interval Setup](#interval-setup) and read by the **Distribution/Dividend Interval** dropdown
on ETF/Stock Setup. It ships with four:

| `Name` |
| --- |
| `Monthly` |
| `Quarterly` |
| `Half Yearly` |
| `Yearly` |

The list is read alphabetically, so it shows as Half Yearly, Monthly, Quarterly, Yearly rather
than shortest-period-first. `Name` is a reserved word in Access and is bracketed everywhere it
appears, the same treatment `TblState`, `TblSuper` and `TblFinancialYear` need.

#### Financial years

`Setup_Financial_Year` maintains `TblFinancialYear`: a `Name` of up to 9 characters (`FY2025-26`
fits exactly) and the two dates the year runs between, both stored `yyyyMMdd` like every other date
in the database and shown as `dd-MMM-yyyy`. The list reads chronologically, by `Start_Date`.

`Name` is treated as the key, the same way `Full_Ticker` is on ETF/Stock Setup: **Add / Update** is
an upsert on it and **Delete** matches on it. Editing a row remembers the name it was loaded under,
so changing the name *renames that year* rather than leaving the old row behind — and renaming onto
a name that already exists is refused rather than merging two years into one. **Clear** abandons the
edit and returns to entering a new year.

A year whose `End_Date` falls before its `Start_Date` is rejected.

`TblETFStocksFinancialYear` holds one row per financial year per portfolio code, carrying that
year's opening and closing investment, what was sold, the on-paper and realised results,
distribution totals, capital gains, loan interest and tax.
[Financial year reconciliation](#financial-year-reconciliation) writes it,
[Financial year historical](#financial-year-historical) reads it back, and Financial Year Setup
maintains the years themselves.

#### Five of its columns were renamed, and the captions with them

The names now say **unrealised** and **realised** rather than *on paper* and *real*. The
stored columns:

| Was | Is |
| --- | --- |
| `On_Paper_Profit_Or_Loss` | `Unrealised_Profit_Or_Loss` |
| `Percentage_On_Paper_Profit_Or_Loss` | `Percentage_Unrealised_Profit_Or_Loss` |
| `Capital_Gains_On_Paper` | `Capital_Gains` |
| `Real_Profit_Or_Loss` | `Realised_Profit_Or_Loss` |
| `Percentage_Real_Profit_Or_Loss` | `Percentage_Realised_Profit_Or_Loss` |

and the captions on [Financial year reconciliation](#financial-year-reconciliation) and
[Financial year historical](#financial-year-historical), in their grids, their entry labels
and their totals:

| Was | Is |
| --- | --- |
| *On Paper Profit/Loss* | *Unrealised Profit/Loss* |
| *Percentage On Paper Profit/Loss* | *Percentage Unrealised Profit/Loss* |
| *Capital Gains On Paper* | *Capital Gains* |
| *Real Profit/Loss* | *Realised Profit/Loss* |
| *Percentage Real Profit/Loss* | *Percentage Realised Profit/Loss* |

The totals on the historical page follow from the grid headings, so *Total On Paper
Profit/Loss* became *Total Unrealised Profit/Loss*, *Percentage Total On Paper Profit/Loss*
became *Percentage Total Unrealised Profit/Loss*, and so on.

**`TblETFStocksSale.Real_Profit_Or_Loss` keeps its name**, because the rename was of this
table only — and so does the *Real Profit/Loss* caption on [ETF/Stock Sale](#etfstock-purchase-and-sale-rules).
The two columns are different things: the sale's is one sale's realised result, this one is
a whole year's. They used to be spelled alike, and anything touching both has to keep them
apart. [Financial year reconciliation](#financial-year-reconciliation) is the one page that
reads both: its **Real Capital Gains** default sums `TblETFStocksSale.Real_Profit_Or_Loss`
while every other column it reads is this table's.

> **Two captions on these pages still use the old wording**, because they are not among the
> five: *On Paper Ending Value* (from `On_Paper_Ending_Value`) and *Real Capital Gains*
> (from `Real_Capital_Gains`). Renaming those columns and captions would finish the job.
> The EOFY pair was brought across separately and now reads *Including Unrealised*.

### ETF/stock purchase and sale rules

Buying and selling are **two pages**, each owning one table: **ETF/Stock Purchase** writes
`TblETFStocksPurchase`, **ETF/Stock Sale** writes `TblETFStocksSale`. There is no stored
transaction type — the table a row lives in *is* its type. Each page shows its own rows for a
chosen date and nothing else, so neither grid carries a column that is always blank.

> These were one page, `ETF_Stocks_Transaction`, with a Buy/Sell dropdown that swapped the entry
> area. Splitting it removed one capability: **a saved row can no longer change type.** On the
> combined page, updating a row with the dropdown flipped deleted it from one table and inserted
> it into the other. To do that now, delete it on the page that owns it and add it on the other.
>
> The rules below apply to whichever page owns the field, and the two pages cross-link through
> the `Process` ▸ ETF/Stock menu.

| Field | Rule |
| --- | --- |
| `Trans_Date` | From the date picker, stored `yyyyMMdd`. |
| `Unit` | Buy: typed, numeric, not negative, at most 4 decimal places. **Sell: derived** — see below. |
| `Cost_Base`, `Fee` | Buy only. Numeric, not negative, at most 2 decimal places. |
| `Total_Cost_Base` | Buy only, derived: `round(Unit x Cost_Base, 2) + Fee`. Not editable. |
| `Real_Total_Cost_Base` | Buy only. **Typed**, with the same guard as `Cost_Base`. Filled in for you with `Total_Cost_Base` as the figures are typed, and shown **as stored** when a row is picked from the table. Neither flag touches it. Whatever is in the box when you press Add or Update is what is saved — see below. **Add, Update and Delete all move the portfolio's running balance** by it. |
| `Original_Cost_Base` | Buy only. Typed, with the same guard as `Cost_Base` — digits and a decimal point, no minus. Holds what the lot originally cost, alongside the `Cost_Base` that later processing may change. |
| `Original_Total_Cost_Base` | Buy only, derived: `round(Unit x Original_Cost_Base, 2) + Fee`. Not editable. The same shape as `Total_Cost_Base`, the Fee included — the only difference between the two is which cost base they are worked out from. |
| `Is_Sold` | Buy only. The Sold checkbox. |
| `Sold_Date` | Buy only. Shown only while Sold is ticked; stored `yyyyMMdd`, otherwise `Null`. |
| `Sale_Id` | **Not typed anywhere.** Generated by **ETF/Stock Sale** when a sale is added, and written to the sale row *and* to every purchase lot that sale closes. A purchase that has never been sold has none. |
| `Portfolio_Code` | **Both pages**, from a dropdown labelled **Portfolio** filled from `TblETFStocksPortfolioCode` and defaulting to `B`, with the chosen code's `Description` shown beside it (`-` when blank). On **ETF/Stock Sale** it also **filters the lots on offer** — see below. It is the first column of the purchase grid and the last of the sale grid. |
| `Selling_Price_Per_Unit` | Sell only. Numeric, not negative, at most 2 decimal places. |
| `Selling_Total_Amount` | Sell only, derived: `round(Unit x Selling_Price_Per_Unit, 2)`. Not editable. |
| `Profit_Or_Loss_On_Paper` | Sale only, derived on **Add** from the lots being sold and restated on **Update** — see below. Shown in the sale grid, red below zero and green above. |
| `Real_Profit_Or_Loss` | Sale only, the same but ignoring what the reinvested lots cost — see below. Shown in the sale grid, coloured the same way. |

> **The two totals differ only by their cost bases.** Both are
> `round(Unit x <cost base>, 2) + Fee`, so the Fee lands in each of them once. With 4 units, an
> original cost of `11.11`, a cost base of `13.50` and a `2.00` fee they read `46.44` and
> `56.00` — `9.56` apart, which is exactly `round(4 x 13.50, 2) - round(4 x 11.11, 2)`.
>
> The one place the Fee is absent from both is the remainder row left by a part sale: that row
> is written with `Fee = 0.00`, because the fee belonged to the original purchase and has
> already been accounted for.

**ETF/Stock Purchase** shows Full Ticker, Currency, Unit, Original Cost Base, Cost Base, Fee, the
three totals, Reinvestment, Sold with its date, and Portfolio. **ETF/Stock Sale** shows Full
Ticker, Currency, a read-only Unit, Selling Price/Unit, Selling Total Amount, its own Portfolio,
and the lot grid beneath. Each page validates only its own fields, and each Portfolio dropdown
carries a description label beside it.

#### Lots that cost nothing

Two things make a lot cost nothing, and each is recorded in a column of its own:

| | Meaning | Held as |
| --- | --- | --- |
| **Reinvestment** | a distribution taken as units instead of cash | `Is_Reinvestment` |
| **Free** | units that arrived at no cost at all | `Is_Free` |

Ticking either **records what the lot is**, and nothing else. The Total Cost Base is
untouched by both — the lot still has a cost base for capital gains — and so, now, is
**Real Total Cost Base**: a lot that cost the portfolio nothing is one you write `0` against,
not one the tick box writes `0` for.

> **This is the one change here with teeth.** Both flags used to force Real Total Cost Base
> to zero, so a reinvested or free lot moved no money whatever else was on screen. They no
> longer do, which means **a free or reinvested lot added without typing `0` in that box is
> saved as having cost its full `Total_Cost_Base`** — and the portfolio's
> `Investment_Amount` moves by it. Nothing already stored changed; this is about what the
> next lot entered will say.

**Reinvestment is a column of its own.** It did not use to be. For most of the page's life
it was **inferred** — read back as *"the real total is zero"*, in the grid and in the
checkbox alike — and later as *"the real total is zero and the lot is not on record as
free"*, once `Is_Free` arrived and gave a second reason for a zero.

That was always a guess at what a row meant rather than a record of it, and it could only
ever be wrong in one direction at a time:

| A lot that | The inference said | Which is |
| --- | --- | --- |
| was reinvested | reinvested | right |
| genuinely cost nothing, and was not ticked free | reinvested | **wrong** — there was no way to say so |
| was ticked both reinvested **and** free | free alone | **wrong** — the page could not show both |
| was reinvested and later had its cost base adjusted | *whatever the adjusted real total says* | **fragile** |

`Is_Reinvestment` records it instead. Both the grid column and the checkbox now read the
column, and ticking the box writes it — so the three cases, paid for, reinvested and free,
are three things the table says rather than three things worked out from one number.

> **The existing rows were filled in from the rule that used to be applied at read time**,
> so nothing changed on screen the day the column arrived:
>
> ```
> Is_Reinvestment = (Real_Total_Cost_Base = 0  AND  Is_Free = False)
> ```
>
> Of the 121 purchase rows, 16 carried a zero real total, 3 of those were on record as
> free, and the remaining **13 were stamped as reinvestments**. A `Null` real total counts
> as zero, the way the page has always read one — there are none today, but a row written
> before the column existed could hold one.

> **Ticking both is now possible, and is stored as both.** The two boxes have never been
> mutually exclusive on screen; it was only the read-back that forced them apart, by
> showing a lot ticked as both as free alone. Each box now shows its own column. Whether
> a lot can sensibly be both is a question for whoever is entering it — the page records
> what it is told.

> The field was added **shaped like `Is_Sold`** — the same `dbBoolean` type and the same
> eight display properties, `DisplayControl` among them — so it opens as a tick box in
> Access rather than as the words `True` / `False`. See
> [All three flags are presented the same way](#all-three-flags-are-presented-the-same-way)
> for why a field made by plain DDL comes out looking different.

**A lot split by a part sale keeps its flags on both halves.** Selling part of a lot closes
the units that went and opens a new row for the rest — and that new row was being written
without `Is_Free`, so **a free lot sold in part quietly stopped being free**. That was a
real defect before this change and would have been a worse one after it: the remainder of a
reinvested lot would have come back as an ordinary paid-for holding, with nothing left
saying otherwise now that the flag, rather than the zero beside it, is what the page reads.
Both flags now travel with the units, onto the closed half and the remainder alike.

**Notes** is a free-text line on the lot, up to 50 characters, **always editable**. Nothing
written stores `Null` rather than an empty string, which is how a lot from before the field
existed reads too. Apostrophes are doubled on the way in, as everywhere free text reaches a
statement.

> **It used to be `Reason_for_Free`, and it belonged to the Free flag rather than to the
> lot.** The box switched off unless Free was ticked, **emptied itself** when Free was
> cleared, and the save threw the text away unless Free was ticked at that moment — so a
> note typed against an ordinary lot silently never reached the table. The column is now
> `Notes`, the box is always live, nothing clears it behind you, and what is in it is saved
> whatever the three flags say.

> The rename went through **DAO**, not SQL: Jet has no `ALTER TABLE ... RENAME COLUMN`, so
> setting the `TableDef` field's `Name` is what does it — in place, keeping the type, the
> 50-character size and every value already written. The three rows that carried a reason
> still carry it, now as a note.

**Real Total Cost Base can be typed over.** It is still filled in as you go — with
`Total_Cost_Base` — but it is no longer read-only, and the figure in the box is the figure
that is saved and the figure the portfolio balance moves by.

**Picking a row from the table shows the figure stored against it**, not one worked out
afresh. It is the one box on the page whose value need not follow from Unit and Cost Base,
so recomputing it on the way in would have shown something other than what is actually on
the row — a lot stored at `0.00` would have come back reading as its full cost. The two
totals beside it *are* recomputed, because they can only ever be what the arithmetic says.

> **The two totals above it are still derived and still locked.** `Original_Total_Cost_Base`
> and `Total_Cost_Base` follow from Unit, the cost bases and the Fee, and there is no sense
> in editing them independently. Real Total is different: it is what the lot *cost the
> portfolio*, which is not always what it is worth on paper. The box is white and regular
> weight, the two above it grey and bold, so the three say what they are.

> **Editing Unit, Cost Base or Fee rewrites it** — it is a default, not a one-off, so type
> the override last. **Ticking Reinvestment or Free does not**, and neither does clearing
> them: a box that is overwritten whenever a tick box moves is not one that can really be
> typed into, so the two flags were taken off it altogether. They have no handlers at all
> on this page any more.

> It is **guarded like the money boxes around it**: required, numeric, not negative, at
> most two decimal places, and digits-only on the way in. It has to be — this is the
> amount Add, Update and Delete move the portfolio's `Investment_Amount` by, so nonsense
> in it would be nonsense in the running balance.

> Adding the **Free** column meant re-measuring the whole fifteen-column grid, because
> `Portfolio Code`, `Currency`, `Sold` and `Reinvestment` were **already clipping their own
> headings** before it arrived. The fill weights are now written as the pixel budget they
> add up to — 943, what the grid has once its scrollbar is off — so each column says what it
> is being given, and every one is at least as wide as its longest heading word and the
> longest value across all 102 real purchase rows. Whole-number weights out of 100 were too
> coarse: the fifteen floors add to 881, leaving 62px of slack that 9.4px steps cannot place.

##### All three flags are presented the same way

`Is_Sold`, `Is_Free` and `Is_Reinvestment` are the same kind of field — Jet `YESNO`,
`DBTYPE_BOOL`, holding `True` or `False`. For a long time the first two did not **look** the
same, in two places at once.

**In the page**, the sold flag was captioned `Sold` and the free one `Is Free`: one named
after what the lot *is*, the other after what the column is *called*. Both now read the way
`Sold` does, on the checkbox and on the grid heading above it — **Reinvestment**, **Free**,
**Sold**, three flags phrased alike. The column name is untouched; only the caption changed.

**In Access**, opening the table showed `Is_Sold` as a tick box and `Is_Free` as the words
`True` / `False`. That is not a difference in the data. A Jet field carries display settings
alongside its type, and the one that decides this is **`DisplayControl`**: `106` is a check
box, and a field without the property at all falls back to a text box.

`Is_Sold` was created in the Access designer, so it has it. `Is_Free` was added later with
`ALTER TABLE ... ADD COLUMN ... YESNO`, and **DDL creates none of these properties** — the
field arrived with the bare 24 that DAO gives every field, against the 33 a designed one
carries. `Is_Free` has since been given the eight display properties `Is_Sold` holds, read
off `Is_Sold` itself rather than written down:

| Property | Value | What it does |
| --- | --- | --- |
| `DisplayControl` | `106` | **the one that shows** — renders the field as a check box |
| `ColumnWidth` | `-1` | datasheet column width; `-1` is "fit the heading" |
| `ColumnOrder` | `0` | datasheet position |
| `ColumnHidden` | `False` | datasheet visibility |
| `TextAlign` | `0` | general alignment |
| `AggregateType`, `ResultType`, `CurrencyLCID` | `-1`, `0`, `0` | totals-row and locale settings Access keeps on every designed field |

`GUID` is the ninth property `Is_Sold` has and `Is_Free` still does not — deliberately. It
is the identifier Access assigns a field, not a display setting, and two fields must not
share one. So the two now sit at 33 properties and 32, differing only there.

`Is_Reinvestment` was added afterwards and was **given the same eight from the start**, by
the same script reading the same source. It is the pattern for anything added to this table
from here: create the field, then copy `Is_Sold`'s display properties onto it, or it opens
in Access looking unlike everything beside it.

> **Nothing in the stored data changed, and no code had to.** The column was already a
> Yes/No; the page already wrote `True` / `False` and read them back the same way for both
> flags, and already showed each as `Y` / `N` in the grid. All 121 purchase rows, and the
> 3 of them flagged free, read exactly as before.

> **Only `Prod` needed the change.** The sample database and the two build copies are made
> by script, so *nothing* in them carries designer properties — there `Is_Sold` is as bare
> as `Is_Free` and the two already matched. The migration is idempotent and checks that the
> pair agree rather than that a particular property exists, so it is a no-op on all three.

> `Notes` — added by the same `ALTER TABLE` as `Is_Free`, back when it was called
> `Reason_for_Free` — is equally bare, and renaming it did not change that. It is a text
> field, so there is no `Is_Sold` to follow — matching it would mean following `Sale_Id`,
> which carries `IMEMode`, `IMESentenceMode` and `UnicodeCompression` as well. Left alone.

##### And the two Yes/No fields outside this table

`TblETFStocksDistributionDividend.Is_Reinvested` — the **Reinvested** tick on
[ETF/Stock Distribution and Dividend](#etfstock-distribution-and-dividend-rules) — was bare
for the same reason as the rest: it was added by DDL rather than drawn in the Access
designer, so Access showed it as the words `True` / `False` where every flag on the
purchase table showed a tick box.

It now carries the **same eight display properties as `TblETFStocksPurchase.Is_Reinvestment`**,
copied off that field by the same script. The two record the same idea in two places — a
distribution taken as units, and the lot those units arrived as — so looking unlike each
other in the table designer was the odd part.

> They match **exactly**, at 32 properties each, with no `GUID` on either. `Is_Sold` has one
> and sits at 33, because Access assigned it when the field was drawn; the two added by
> script never got one, and copying a `GUID` from one field onto another is the one thing
> this script will not do.

> **Nothing changed but how Access draws it.** The column keeps its name, its `dbBoolean`
> type and all 29 rows — 24 reinvested, 5 not, none `Null`. No code reads it any
> differently: every statement that names it compares against `True` / `False`, which a
> display property does not touch. Four pages read it — Distribution and Dividend,
> Dividend History, Financial Year Reconciliation and Ticker Historical Data — and none
> needed a line changed.

`TblETFStocksPortfolioCode.Is_Main` — the **Main** marker on
[ETF/Stock Portfolio Code Setup](#screens), and the column behind the **Main Only** box on
seven other pages — was the last bare one, and has had the same eight copied onto it from
the same source.

> **It is read in more places than any other flag in the database** — **25** references
> across nine files, every one of them either `[Is_Main] = True` in a `WHERE` or an
> `IIf(Is_Main = True, 0, 1)` in an `ORDER BY`. None of them changed, and none could: a
> display property is what Access draws the field with, not what the field holds. Its 6
> rows — 4 main, 2 not, none `Null` — read exactly as before.

**Every Yes/No field in the database now draws as a tick box.** All six carry
`DisplayControl = 106`:

| Table | Field | Properties | Where it came from |
| --- | --- | --- | --- |
| `TblAcctRef` | `Current_Asset` | 31 | drawn in the designer; the one field that also carries an explicit `Format` of `Yes/No` |
| `TblETFStocksPurchase` | `Is_Sold` | 33 | drawn in the designer, so it has a `GUID` |
| `TblETFStocksPurchase` | `Is_Free` | 32 | added by DDL, given the eight afterwards |
| `TblETFStocksPurchase` | `Is_Reinvestment` | 32 | created by script **with** the eight |
| `TblETFStocksDistributionDividend` | `Is_Reinvested` | 32 | added by DDL, given the eight afterwards |
| `TblETFStocksPortfolioCode` | `Is_Main` | 32 | added by DDL, given the eight afterwards |

> The four at 32 match each other **exactly**. `Is_Sold` differs only by its `GUID`, which
> is never copied, and `Current_Asset` sits in a different table with a `Format` of its own.

##### Both were then rebuilt at the end of their tables

`Is_Reinvested` and `Is_Main` are the **last column** of their respective tables. Both
already were — by `OrdinalPosition`, by the OLE DB column schema and by what `SELECT *`
hands back — and both have since been rebuilt there explicitly, so the position is one
the table was given rather than one it happened to have.

> **The rebuild was not what fixed Access, though.** Both fields went on showing up as the
> *first* column in the table designer afterwards, because the table's own column order is
> not what Access lays a datasheet out by. See
> [Why a column can show first when it is stored last](#why-a-column-can-show-first-when-it-is-stored-last)
> below, which is the actual cause and the actual fix.

**Jet cannot reorder a column in place.** DAO's `OrdinalPosition` is read-only on an
existing field and there is no `ALTER TABLE ... ALTER COLUMN POSITION`. The only way is to
build the column again where you want it, which for *last* is five steps:

```
1.  ALTER TABLE t ADD COLUMN <field>_tmp YESNO      a new column always lands last
2.  UPDATE t SET <field>_tmp = <field>              carry the values across
3.  ALTER TABLE t DROP COLUMN <field>               the original goes
4.  DAO: TableDefs(t).Fields(<field>_tmp).Name      the copy takes its name back
5.  re-create the 8 display properties              a new field has none
```

> **Step 3 is the destructive one, so it is fenced on both sides.** The whole column is
> read into memory first, keyed by enough of the rest of the row to identify it —
> `Portfolio_Code` for one table, `Pay_Date` + `Full_Ticker` + `Portfolio_Code` +
> `Total_Amount` for the other, both checked for uniqueness before anything begins. Step 2
> is then proved row for row **before** step 3 runs, and the whole column is compared
> against the snapshot afterwards. Any mismatch throws.

> It also refuses to start if the column is part of an index, takes part in a relation, or
> is named by a saved query — all three would be lost with the column. Neither of these
> two is, and `TblETFStocksPortfolioCode`'s `PrimaryKey` on `Portfolio_Code` is checked
> again afterwards and survives.

> **`OrdinalPosition` leaves a gap after a drop.** The surviving fields keep the numbers
> they had, so an eight-column table reads `0 1 2 3 4 5 6 8` rather than `0`..`7`. "Last"
> is therefore the **highest** ordinal on the table, not `Fields.Count - 1` — a check
> written the obvious way fails on a table that is perfectly correct. The OLE DB schema
> renumbers them contiguously and `SELECT *` is unaffected, which is why the script
> confirms the position that way too.

> Nothing moved: 29 distributions (24 reinvested) and 6 portfolio codes (4 main), every
> value unchanged row for row, both columns still `dbBoolean` with the same 32 properties
> as `Is_Reinvestment`. No code changed either — the names and types are the same, and
> nothing depends on column *order*: every read in the application is by column **name**
> (`reader["Is_Main"]`), never by position. A handful of `SELECT *` statements exist
> elsewhere in the codebase, none against these two tables, and they read by name too.

##### Why a column can show first when it is stored last

Access does **not** lay a datasheet out by the table's column order. It lays it out by
**`ColumnOrder`**, the per-field display property — and the two can disagree.

A field carrying an explicit `ColumnOrder = 0` has a *position*. A field with no such
property has *none*. Those are different states, and they do not sort together: the one
with an explicit position goes to the front, and everything else follows in table order
behind it. A table is only laid out the way it reads when **every** field agrees.

Thirteen of the sixteen tables here always did. The three that did not were the three
with a field added or altered by DDL rather than drawn in the designer:

| Table | Carried `ColumnOrder` | Did not | What Access showed |
| --- | --- | --- | --- |
| `TblETFStocksDistributionDividend` | `Is_Reinvested` only | the other 7 | `Is_Reinvested` **first** |
| `TblETFStocksPortfolioCode` | `Is_Main` only | the other 2 | `Is_Main` **first** |
| `TblETFStocksPurchase` | all but `Notes` | `Notes` | `Notes` **last**, not in its own place |

The first two are self-inflicted: the eight display properties copied onto those flags to
give them a tick box include `ColumnOrder`, and copying it onto one field in a table where
no other field had it is exactly what moved them. The third is older — `Notes` arrived by
`ALTER TABLE` as `Reason_for_Free` and never had them.

All three are now even: **10 fields** were given `ColumnOrder`, `ColumnWidth` and
`ColumnHidden`, copied from a field in their own table that already carried them, so every
field in every table agrees and Access falls back to the table's order. Nothing in the
data moved — these are display properties, and the counts are the same on both sides of
the change.

> **The lesson for next time.** Copying a field's display properties wholesale is how the
> last several changes gave new fields their tick box, and it is the right thing to do
> — but `ColumnOrder` is positional, so it must be copied to **every** field in the
> target table or to none. Giving it to one field in isolation moves that field to the
> front of the datasheet, which looks exactly like the column having been added in the
> wrong place.

> It also explains why the rebuild above changed nothing visible: the physical position
> was never the problem, so putting the column back in the position it already held could
> not have been the answer. The rebuild is still sound and still verified — it is just
> not what was wrong.

#### Merging two portfolio codes into one

`OB` ("Oz Betashares Direct") and `JB` ("J Betashares Direct") were two codes for what had
become one holding. They are now a single code **`B`**, "Main Betashares Direct", marked
**Main**.

Eight tables carry a `Portfolio_Code`. Six were a straight recode; two had a row under each
old code that had to become one row under the new one:

| Table | Rows | What happened |
| --- | --- | --- |
| `TblETFStocksPortfolioCode` | 2 —> 1 | one row: `B`, "Main Betashares Direct", `Is_Main` true |
| `TblETFStocksPortfolio` | 2 —> 1 | `Cash`, `Investment_Amount` and `Cash_In_USD` each summed |
| `TblETFStocksDistributionDividend` | 27 —> 21 | **6 pairs folded**, 15 singletons recoded — see below |
| `TblETFStocksPurchase` | 110 | recoded |
| `TblETFStocksPortfolioInvestment` | 30 | recoded |
| `TblETFStocksCostBaseAdjustment` | 4 | recoded |
| `TblETFStocksFinancialYear` | 1 | recoded |
| `TblETFStocksSale` | 0 | neither code had ever sold anything |

**The distributions are the only place rows were combined.** Where `OB` and `JB` both had a
payment on the same `Pay_Date` for the same `Full_Ticker`, the two became one: `Entitled_Unit`
and `Total_Amount` summed, `Currency` and `Amount_Per_Unit` carried across unchanged, and
`Is_Reinvested` set **true**. Six pairs qualified; every `JB` distribution had an `OB` partner,
so the 15 rows left over were `OB` singletons that were simply recoded.

> **`Total_Amount` is the sum of the two stored totals, not the rate re-applied.** Each half
> had already been rounded to the cent, so for two of the six pairs the sum and
> `units x Amount_Per_Unit` disagree by a cent — `A200.AX` comes to `5.19` where the rate
> gives `5.20`, and `JPEQ.AX` on the 29th to `4.17` where it gives `4.18`. Summing is what
> conserves the money: the distribution total across the merge is `47.44` before and after,
> and recomputing would have quietly invented two cents.

> **Five of the six folds reclassified money as reinvested.** In five pairs the `JB` half was
> `Is_Reinvested = False` while the `OB` half was true; the combined row is true, which moves
> **$2.44** from not-reinvested to reinvested. That split is what
> [Financial Year Reconciliation](#financial-year-reconciliation) totals its two
> distribution boxes from, so a reconciliation re-derived after the merge will differ from
> one saved before it by that much.

**Nothing else moved.** Every total was taken before and compared after, and all of them
are unchanged to the cent:

```
distributions   82.7222 units, 47.44 total
portfolio       cash 0.00, invested 4,472.03, USD cash 0.00   (3,548.30 + 923.73)
purchases       real cost base 4,476.56
investments     4,472.33
```

> **The default portfolio moved with it.** Three places named `OB` as the code a fresh entry
> starts on — `Set_Default_Flag` on the Purchase page, the equivalent on the Sale page, and
> the shared dropdown filler in `Mdl1`. **All three now name `B`.**
>
> Leaving them would not have crashed anything. `Mdl1` ends with
> `ComboFlag.Text = ComboFlag.Items[0]` when the code it is looking for is not in the list,
> so the dropdown would have fallen back to whichever code sorts first — `AB`, a minor
> portfolio, on the live data. Every new purchase and sale would have quietly started on
> the wrong one. That is the bug that was avoided, not one that happened.
>
> **`AB` is not written down anywhere.** It is only what sorting first happens to produce
> today; add a code beginning with a digit and it would be that one instead. The only
> portfolio code the application names in source is the default, and that is `B` in all
> three places.

> The sample database and the two build copies carry the code but none of the data, so
> their single seed code was renamed and nothing else was touched — in particular no
> balance row was invented for a database that had none.

##### And two more codes shortened the same way

The two broker portfolios followed, as plain renames rather than merges — one old code
to one new code, nothing folded together:

| Was | Is | Description | Rows moved |
| --- | --- | --- | --- |
| `OE` | **`E`** | "Oz eToro" —> **"Main eToro"** | 7 |
| `OW` | **`W`** | "Oz Webull" —> **"Main Webull"** | 13 |

Four tables held rows under them — `TblETFStocksPortfolio`, `TblETFStocksPortfolioCode`,
`TblETFStocksPortfolioInvestment` and `TblETFStocksPurchase`. The other four that carry a
`Portfolio_Code` had none, so the recode was a no-op there. Both codes keep `Is_Main`
**true**, which they already were; only the code and the description changed.

```
E   invested 113.02, cost base 113.02, movements 113.01   (3 purchases, 2 movements)
W   invested 390.41, cost base 269.93, movements 390.41   (6 purchases, 5 movements)
```

> **The recode runs over every table with the column, not the four that have rows.** A
> code left behind in a table nobody thought of is a portfolio half renamed, and the
> cost of recoding a table that has none of it is nothing. Afterwards every row in every
> table is checked against the code list: a row naming a code that is not on it would be
> an orphan, and there are none.

> **Nothing else moved and no code had to change.** Each total was taken before and
> compared after; the row counts are identical because nothing was combined. The five
> codes now on file are `AB`, `B`, `DB`, `E` and `W`, and the only one the application
> names in source is still the default, `B`.

#### Both pages move the portfolio's balance

`TblETFStocksPortfolio` holds one running row per portfolio code — its `Cash` and the
`Investment_Amount` bought out of that cash. **Buying and selling both move it**: a purchase adds
what it really cost, and a sale releases what the lots it closed **originally** cost.

**ETF/Stock Purchase.** `Real_Total_Cost_Base` is what a purchase actually cost, so it shifts that
figure out of the cash and into the invested amount:

```
Cash              = Cash - <shift>
Investment_Amount = Investment_Amount + <shift>
```

| Button | `<shift>` |
| --- | --- |
| **Add** | `+ Real_Total_Cost_Base` |
| **Update** | `new Real_Total_Cost_Base - stored Real_Total_Cost_Base` — the difference, so only what changed moves |
| **Delete** | `- stored Real_Total_Cost_Base`, giving the whole cost back |

**Which cash a purchase comes out of** depends on its currency against the portfolio's own
`Currency`:

| Purchase currency | What moves |
| --- | --- |
| **Same as the portfolio** (or the portfolio has no currency, or no row yet) | `Cash` and `Investment_Amount`, as above |
| **`USD`**, in a portfolio held in something else | `Cash_In_USD = Cash_In_USD - <shift>` only |
| **Anything else** | nothing — the purchase is still saved, and the success message says the cash was left alone |

`Cash_In_USD` is a second, US dollar cash balance on the same row, for buying US-listed securities
out of a portfolio held in, say, AUD. `Investment_Amount` is a figure in the portfolio's currency, so
a USD purchase out of an AUD portfolio **does not add to it** — dollars and Australian dollars cannot
be summed. An **Update that changes the currency** (or the portfolio) gives the stored cost back
under the stored currency and takes the new cost under the new one, so a purchase switched from
`AUD` to `USD` moves its cost from `Cash` to `Cash_In_USD` rather than leaving it on the wrong
balance.

The column was added with `ALTER TABLE TblETFStocksPortfolio ADD COLUMN Cash_In_USD DECIMAL(22,2)`,
so it sits last, and existing rows were stamped `0`. A new row written by the Purchase or Investment
page starts it at `0`, and so does one written by the Sale page. Rows that predate all three can
still hold `Null`, which the pages that read it treat as `0`. It can be corrected by hand in the
[ETF/Stock Investment](#etfstock-investment-rules) edit panel.

**ETF/Stock Sale.** The proceeds come into the cash, and what the lots the sale closed
**originally cost** leaves the invested amount:

```
Cash              = Cash + Selling_Total_Amount
Investment_Amount = Investment_Amount - SUM( TblETFStocksPurchase.Original_Total_Cost_Base )

over the lots stamped with this sale's Sale_Id
```

| Button | Movement |
| --- | --- |
| **Add** | cash `+ Selling_Total_Amount`, invested `-` the closed lots' `Original_Total_Cost_Base` |
| **Update** | invested `+` what the **previously** closed lots originally cost, `-` what the lots closed **now** originally cost. Which lots a sale closed is fixed by its `Sale_Id` and an update does not re-settle them, so those two are the same figure and cancel — leaving the cash to move by the **difference in proceeds** alone. They only come apart when the portfolio or the currency changes, and then the whole sale moves from one balance to the other |
| **Delete** | the whole sale undone: cash `- stored Selling_Total_Amount`, invested `+` what the closed lots originally cost, which are held again |

All three read that sum **from the database**, over the purchase rows carrying the sale's
`Sale_Id`, rather than adding up the lot grid. Add reads it back immediately after settling
the lots, which is the same query Update and Delete will run later — so undoing a sale gives
back exactly what making it took away, to the cent, including when a lot was **sold in part**
and its `Original_Total_Cost_Base` was restated for the units that actually went.

**Which cash the proceeds go into** depends on the sale's currency against the portfolio's own,
the mirror of the purchase table above:

| Sale currency | What moves |
| --- | --- |
| **Same as the portfolio** (or the portfolio has no currency, or no row yet) | `Cash` and `Investment_Amount`, as above |
| **`USD`**, in a portfolio held in something else | `Cash_In_USD = Cash_In_USD + <proceeds>` only |
| **Anything else** | refused before anything is written |

**The two USD sides round-trip.** A `USD` purchase out of an AUD portfolio takes its cost out
of `Cash_In_USD` and adds nothing to `Investment_Amount`, because that figure is in the
portfolio's own currency and dollars cannot be summed into it. The sale puts the proceeds back
into `Cash_In_USD` and releases nothing — there is nothing to release, since the purchase never
put anything there. Buy for `200.00` and `Cash_In_USD` falls `200.00`; sell for `300.00` and it
rises `300.00`, leaving the hundred of profit exactly where it belongs and `Cash` and
`Investment_Amount` untouched throughout.

> A sale in a **third** currency is still refused, because there is nowhere for it to go: the
> portfolio keeps two balances, its own and a US dollar one. That is the one place the sale
> page is stricter than the purchase page, which saves such a row and leaves the cash alone.
> The difference is deliberate — a purchase that moves no cash is a lot you still hold and can
> correct later, while a sale that moves no cash is proceeds that have vanished.

**Why the original cost and not what the lot is carried at.** Three cost figures sit on a
purchase row and they are not the same number:

| Column | What it holds |
| --- | --- |
| `Original_Total_Cost_Base` | what the units cost when they were **bought**, never restated afterwards except to split a lot |
| `Total_Cost_Base` | the same figure **plus any cost base adjustment** recorded against the ticker since |
| `Real_Total_Cost_Base` | `Total_Cost_Base`, or `0` for a lot that arrived as a **reinvested** distribution rather than being paid for |

A purchase adds its `Real_Total_Cost_Base`, which at the moment of buying is also its
`Original_Total_Cost_Base`. **ETF/Stock Cost Base Adjustment** then changes `Cost_Base`,
`Total_Cost_Base` and `Real_Total_Cost_Base` and **does not touch**
`Investment_Amount` or the original columns. So releasing the adjusted figure on the way out
left a residue behind — buy at `50.00`, adjust the ticker up by `10.00`, sell, and the
invested amount ended `10.00` **below** where it began on a holding fully disposed of.
Releasing the original cost closes that: what the purchase put in is what the sale takes out.

> **A reinvested lot is the one case that does not cancel.** It cost no real money, so buying
> it added nothing — but it does have a cost base, and selling it now releases that. The
> units were investment while they were held, and this is the figure that says so; it is also
> the figure **ETF/Stock Financial Year Reconciliation** takes out of a year through its own
> `Sold_Amount`, so the two pages now answer the question the same way.

The cash side is unchanged: the proceeds come in whole, so a sale's effect on net worth is
still the proceeds less whatever left the invested amount. An **Update** that changes neither
the lots nor the proceeds moves nothing at all.

**The two pages round-trip for a lot that was paid for.** Buy one for `800.00` and the invested
amount rises `800.00`; sell it and the same `800.00` comes back out, whatever it sold for and
whatever its cost base has been adjusted to since. Delete the sale and it goes back in, with
the lot held again.

##### The details that are easy to get wrong

- **Update and Delete use the *stored* figures, not what the boxes are showing.** Both act on the
  row as it stands in the database, and the entry fields — including the derived
  `Real Total Cost Base` and `Selling Total Amount` — may have been edited since the row was
  selected. Reading the box would give back the wrong amount: select a `1,205.00` purchase, change
  the Unit on screen, press Delete, and the box may read `11,993.00` while what actually left the
  portfolio was `1,205.00`. A sale's released cost is likewise read from **the lots stamped with
  its `Sale_Id`**, before Delete releases them.
- **Changing the Portfolio as part of an Update moves the whole thing between balances.** On a
  purchase the stored cost goes back to the old portfolio in full and the new cost is taken from
  the new one in full; on a sale the proceeds and the released cost move together the same way —
  not the difference, which would leave the old portfolio still carrying figures that are no
  longer its own. Both portfolios are named in the success message.
- **The movement happens once per row touched.** Identical rows are indistinguishable without a
  key, so one Update or Delete can affect several — the page already warns how many. The balance
  moves by that many multiples, or it would drift by every row but the first.
- **A portfolio code with no running row yet gets one written.** The codes live in
  `TblETFStocksPortfolioCode` and the balances in `TblETFStocksPortfolio`, so a purchase can name a
  code that has never had a balance. Updating nothing would lose the movement silently; this is
  what `ETF_Stocks_Investment` does with a movement against a new portfolio.
- **A sale in a currency the portfolio is not held in is refused unless it is `USD`**, on both
  Add and Update, before anything is written. `Cash` and `Investment_Amount` are single figures
  and amounts in different currencies cannot be added together — the same rule
  `ETF_Stocks_Investment` applies. `USD` is the exception because the portfolio keeps a second
  balance for it. For anything else, change the currency or edit the portfolio first.
  **A purchase is not refused at all**: in `USD` it moves `Cash_In_USD`, and in any other
  foreign currency it is saved without touching the balance.
- **An Update that changes the portfolio *or the currency* moves the whole sale**, not the
  difference — off the balance it was on, under the currency it was **stored** in, and onto
  the one it now belongs to under the new one. Which balance a sale sits on is decided by both
  together, so a sale switched from `AUD` to `USD` in the same portfolio moves its proceeds
  from `Cash` to `Cash_In_USD` and puts the released cost back into `Investment_Amount` on the
  way, exactly as the purchase page does. Moving only the difference across such a change would
  leave the old balance carrying figures that are no longer its own.
- **The success message says where the portfolio now stands** — cash, cash in USD and invested —
  so the movement is visible without going to another page.

> **A sale with no `Sale_Id`** — only rows predating that field — cannot say which lots it
> closed, so it releases nothing from the invested amount. Its proceeds still move the cash.

#### The Sale Id

Every sale is stamped with an identifier built when the sale is added:

```
<Trans_Date> _ <Full_Ticker> _ <Portfolio_Code> _ <HHmmss>
```

for example `20260906_ZZSID.AX_OB_154511`. The same value goes onto the sale row and onto every
purchase lot the sale closes, so the two sides can be tied back together — one sale that settles
three lots leaves the same id on all four rows. **ETF/Stock Purchase** shows it in a `Sale Id`
column, beside a `Sold Date` column showing `Sold_Date` as `dd-MMM-yyyy`; **ETF/Stock Sale** shows
it as the first column of its own table.

The **remainder row left by a part sale is deliberately not stamped** — those units were not sold,
so they carry no sale id and no sold date, and they stay available to a later sale.

> **The id can be too long for its column, and the page checks before writing.** `Sale_Id` holds
> 50 characters. The parts add up to 8 + 1 + `Full_Ticker` + 1 + `Portfolio_Code` + 1 + 6, and
> `Full_Ticker` alone can be 31 with `Portfolio_Code` 5 — **53 at worst**. Real tickers are far
> shorter (`ZZSID.AX_OB` gives 27), but rather than let Access reject the insert with an opaque
> error, **ETF/Stock Sale** measures the id first and refuses with a message naming the length.
> Nothing is written when that happens. Widening the column to 60 would remove the limit
> entirely.

#### The purchase table

**ETF/Stock Purchase** lists its own rows for the chosen date, portfolio first:

```
Portfolio Code | Full Ticker | Currency | Unit |
Original Cost Base | Cost Base | Fee |
Original Total Cost Base | Total Cost Base | Real Total Cost Base |
Reinvestment | Sold | Sold Date | Sale Id
```

`Reinvestment` and `Sold` read `Y` or `N` — the first derived from `Real_Total_Cost_Base == 0`
rather than stored, the second from `Is_Sold`. `Sold Date` shows `Sold_Date` as `dd-MMM-yyyy` and
`Sale Id` the sale that closed the lot; both are blank while the lot is still held.

#### The sale table

**ETF/Stock Sale** lists its own rows for the chosen date:

| Column | Source |
| --- | --- |
| `Sale Id` | `Sale_Id` — blank on a sale recorded before the column existed |
| `Full Ticker`, `Currency`, `Unit` | as stored |
| `Selling Price/Unit`, `Selling Total Amount` | as stored |
| `Portfolio Code` | `Portfolio_Code`, `-` when none |
| `Profit/Loss On Paper` | `Profit_Or_Loss_On_Paper`, with a dollar sign |
| `Real Profit/Loss` | `Real_Profit_Or_Loss`, with a dollar sign |

The two profit columns are **coloured by sign** — red below zero, green above it, and left alone
at exactly zero, the same rule the reconciliation pages use. A loss reads `-$56.78`, with the
minus outside the dollar sign rather than Excel's bracketed form.

#### Reading a stored sale back

Picking a row in the sale table turns the page from *entering* a sale into *reading one back*:

- A **Sale Id** line appears under Unit, showing that sale's `Sale_Id`.
- **Unit** and **Selling Total Amount** are filled from the stored row rather than recomputed.
- **Add is hidden** — there is nothing to add while a stored sale is on screen.
- The unsold-lot list is replaced by **Purchases closed by this sale**, every
  `TblETFStocksPurchase` row carrying that `Sale_Id`:

| Column | Source |
| --- | --- |
| `Purchase Date` | `Trans_Date`, shown `dd-MMM-yyyy` |
| `Unit` | `Unit` |
| `Purchase Price / Unit` | `Cost_Base`, with a dollar sign |
| `Purchase Amount` | `Total_Cost_Base`, with a dollar sign |
| `Real Purchase Amount` | `Real_Total_Cost_Base`, with a dollar sign — `0` for a reinvested lot |

Two totals sit under that table, adding up the two money columns above them:

| Label | Adds up |
| --- | --- |
| `Total Purchase Amount` | every `Purchase Amount` |
| `Total Real Purchase Amount` | every `Real Purchase Amount` |

Both carry a dollar sign under the usual rule — only when every lot that fed the total shares one
dollar currency, since adding AUD to USD gives an amount in neither. They are the very figures
Update subtracts from the proceeds, so what the profit is worked out from is on screen rather than
implied.

Clearing the entry area, or finishing an Add, Update or Delete, puts the page back into entry
mode: Add returns and the unsold lots come back.

**Update** restates both profit figures from that table rather than trusting what was stored:

```
Profit_Or_Loss_On_Paper = Selling_Total_Amount - SUM(Purchase Amount)
Real_Profit_Or_Loss     = Selling_Total_Amount - SUM(Real Purchase Amount)
```

so a reinvested lot, whose real amount is `0`, leaves all of its proceeds as real profit.

> A sale with **no `Sale_Id`** cannot say which lots it closed, so that table is empty and the
> sums would be zero. Restating from that would silently rewrite the profits as the whole
> proceeds, so Update **leaves those two columns alone** for such a sale and changes only the
> fields on screen.

**Delete** releases the holding before removing the sale: every purchase row carrying that
`Sale_Id` has `Is_Sold` set back to false and its `Sold_Date` and `Sale_Id` cleared, so the units
are available to sell again.

> Releasing does not re-merge a lot that the sale split. A part sale leaves a closed row and a
> remainder row; deleting the sale makes both available again, but as **two lots rather than the
> one** they were before. The units and the money are unchanged — only the grouping differs.

#### Selling against lots

A sale is not entered as a bare quantity. **ETF/Stock Sale** always lists the ticker's unsold
purchases **held in the chosen Portfolio** — the grid is part of the page rather than something
a type dropdown reveals — and the units come from the lots they are actually being taken out of.
Changing either the ticker or the Portfolio redraws the list, because units can only be sold out
of the portfolio holding them — selling from one portfolio leaves another's lots alone. The code
chosen here is stored on the sale as its `Portfolio_Code`:

| Column | Source |
| --- | --- |
| `Purchase Date` | `Trans_Date`, shown `dd-MMM-yyyy`. |
| `Unit` | `Unit` — how many are held in that lot. |
| `Purchase Price / Unit` | `Cost_Base` |
| `Real Purchase Amount` | `Real_Total_Cost_Base` — `0` for a reinvested lot, so it is visible as costing nothing. |
| `Sold Unit` | **Editable.** Numeric-only keystrokes, not negative, at most 4 decimal places, and never more than that lot's `Unit`. |

The **Unit** box is read-only and holds the sum of every `Sold Unit`, so `Selling_Total_Amount`
follows the lots automatically. Adding a sale with nothing allocated is refused.

**Add** generates the sale's [`Sale_Id`](#the-sale-id), writes the `TblETFStocksSale` row, then
settles each lot it drew from — stamping that same id on every one, so the sale can find them
again afterwards:

When a **part sale splits a lot**, the remainder row keeps the original figures rather than
starting blank: `Original_Cost_Base` is carried across unchanged (it is a per-unit figure) and
`Original_Total_Cost_Base` is restated for the units that remain. Without that, selling part of
a holding would silently leave rows with no original cost recorded.

| Case | Effect on `TblETFStocksPurchase` |
| --- | --- |
| Whole lot sold | The row is closed as it stands — `Is_Sold = True`, `Sold_Date` set, `Sale_Id` stamped with the sale's id. |
| Part of a lot sold | The row is cut down to the units **sold**, closed and stamped the same way, keeping the original `Fee`; a **new open row** carries the remainder with `Fee = 0` and **no** `Sold_Date` or `Sale_Id`, since those units were not sold. |

So a 10-unit lot at 50.00 with a 9.95 fee, selling 3, leaves a closed `3 @ 50.00` row totalling
`159.95` and an open `7 @ 50.00` row totalling `350.00`. The portfolio still shows 7 units held —
the closed side is the part that left.

#### Profit recorded against a sale

Add also works out what the units being sold originally cost, and stores two figures on the sale
row. Both start from `Selling_Total_Amount` and subtract a cost totalled over the lots the sale
draws from, where each lot contributes:

```
lot cost = round(round(Sold Unit x Purchase Price / Unit, 2) + Fee, 2)
```

The `Fee` there is **that purchase lot's own fee**, not a fee on the sale, and the closed part of a
lot carries the whole of it — the same rule the split below uses.

| Field | Cost subtracted |
| --- | --- |
| `Profit_Or_Loss_On_Paper` | Every lot contributes its `lot cost`. |
| `Real_Profit_Or_Loss` | A lot whose `Real_Total_Cost_Base` is `0` contributes **nothing**; every other lot contributes its `lot cost`. |

So a DRIP lot costs nothing real, and all of its proceeds land in `Real_Profit_Or_Loss` — which is why
`Real_Profit_Or_Loss` is the larger of the two whenever a reinvested lot is sold. Selling 10 units bought
at 100.00 with a 9.95 fee, 5 DRIP units, and 3 of a lot bought at 120.00 with a 5.00 fee, at
150.00 each, gives proceeds of `2,700.00` against `1,924.95` on paper and `1,374.95` real —
`775.05` and `1,325.05`.

This arithmetic deliberately mirrors the settlement below, so the profit on a sale always agrees
with the cost left behind on the closed purchase rows.

> Both figures are written on **Add**, and **restated on Update** — a sale now records which lots
> it closed, through the `Sale_Id` it stamps on them, so its cost basis can be found again. Update
> re-reads those lots and recomputes both profits from the two totals shown under the table. A sale
> carrying no `Sale_Id` cannot name its lots, so Update leaves its profits untouched rather than
> rewriting them from an empty table.
>
> Update still does **not** re-settle the lots themselves: changing the units on a stored sale
> changes the sale row, not which purchases are closed. To change what was sold, delete the sale —
> which releases its lots — and enter it again.

`Total_Cost_Base` is recomputed on both rows, and `Real_Total_Cost_Base` follows the DRIP rule:
**zero stays zero**, so splitting a reinvested lot leaves both halves at `0` rather than
inventing a cost. Because the purchase table has no key, each lot row remembers the values it was
read with and the update matches on all of them.

**Sold Date** is nested one level deeper: it appears only when the Sold box is ticked on a Buy,
and unticking clears the value as well as hiding it, so a stale date cannot survive out of sight.
Both date pickers share the single `MonthCalendar` on the form, routed by a `CalTarget` flag —
picking a transaction date reloads the day's grid, picking a sold date deliberately does not.

The **Reinvestment** checkbox is **not stored**. The form re-derives it on selection as
`Real_Total_Cost_Base == 0` — a lot bought with no real money is one that was reinvested. It was
labelled *DRIP* until it was renamed, and the grid column now reads **Reinvestment** too; only the
identifier `chkDRIP` still carries the older word, so searching the code for the on-screen label
will not find it.

> **Access stores Yes/No `True` as `-1`.** A `WHERE Is_Sold = 1` matches nothing and fails
> silently. Compare against `True`/`False` instead — the same applies to `Is_Main`,
> `Is_Reinvested` and `Is_Sold`, which are written as literals rather than `1`/`0`. Likewise,
> `Currency` is a reserved
> word: it needs brackets in DDL (`[Currency]`), though plain DML tolerates it.
>
> A Yes/No column **added to an existing table lands as `False` on every row**, so a migration that
> wants `Yes` has to follow the `ALTER` with an `UPDATE`.

Neither table has a primary key — the same ticker can be bought twice on one day, so no
combination of columns is reliably unique. Update and delete therefore match on **all of the
row's original column values**, and each grid row remembers which table it came from. If two
identical transactions exist on one date, the form says so and asks before touching both.
Changing an existing row's type moves it between the tables (delete then insert), since an
in-place update cannot cross tables.

### Diversification

Holdings can be classified along several axes at once. `TblETFStocksDiversificationType` names the
axes, and `TblETFStocksDiversification` holds the values available within each one — its `Type`
column carries the `Name` of a row in the type table.

| Type | Values |
| --- | --- |
| `Asset Class` | Stock, Commodity, Defensive Asset |
| `Investment Style` | High Growth, High Yield, Market Capitalization Driven, Other |
| `Geographic` | Australia, US, Ex Australia and Ex US, Other |

The diversification table is keyed on **`(Type, Name)`**, so the same name can appear under two
different types — `Other` exists under both Investment Style and Geographic — while a duplicate
within one type is rejected.

Deleting a type that still has values is refused with a count of what depends on it. Nothing in
the database enforces that link, so the check lives in `Setup_ETF_Stocks_Div_Type`.

#### Allocation

`Setup_ETF_Stocks_Div_Alloc` splits one ticker across the values of **one type at a time**. It
lists every value of the chosen type with an editable percentage, shows a running total that is
green at 100 and red otherwise, and **refuses to save at any other total**.

Saving rewrites that ticker-and-type in one pass — delete, then re-insert — so the stored data can
never be left part-way at a total other than 100. Only non-zero rows are written, so an unused
value simply has no row. `Clear All` drops the whole type for that ticker after a confirmation.

`TblETFStocksDiversificationAllocation` is keyed on **`(Full_Ticker, Diversification_Type,
Diversification_Name)`**. The type is stored rather than looked up by name, because names repeat
across types: without it a ticker could not hold both an Investment Style `Other` and a Geographic
`Other`, and the per-type totals could not be grouped correctly.

### Portfolio diversification

`ETF_Stocks_Portfolio_Diversification` takes the same **Portfolio** dropdown and **Main Only**
checkbox as the summary page — same filters, same defaults — and re-cuts the holdings as **one pie
chart per diversification type**. The charts are built at run time from
`TblETFStocksDiversificationType`, so adding a type adds a chart with no code change.

A slice is a ticker's weight in the portfolio, split by how that ticker is allocated:

```
slice(type, name) = SUM over tickers of  portfolio share of ticker  x  allocation %  / 100
```

where the portfolio share is the same `Total Current Amount / Total Portfolio Current Amount`
the summary page shows in its **Percentage from whole portfolio** column. An unpriced holding has
no current amount, so it carries no weight into any pie.

**Every holding is valued in Australian Dollar before its share is worked out.** A share is
one holding's value over the whole portfolio's, so the values have to be in one currency
before they can be added — and until this was fixed they were not. The page took each
latest price at face value whatever it was quoted in, so a US holding counted its dollars
as though they were Australian ones and every slice on every pie was wrong.

> **On the recorded holdings that was worth 2.09 percentage points.** `SCHD`, the one US
> ticker, is priced at `35.61` USD — `50.7498` AUD at the October 2026 rate. Its share was
> showing as **5.30 %** and is **7.39 %**. Every Australian holding was correspondingly
> overstated, each by a fifth of a point or so, and the portfolio's value read `5,466.89`
> where it should have read `5,590.07`.

The conversion is the one the rest of the application uses — `TblCurrRate` holds IDR per
one unit of a currency, so a figure reaches AUD by way of the rupiah:

```
AUD = amount x rate(currency) / rate(AUD)
```

> **It is deliberately the same arithmetic, at the same month's rate, as
> [ETF/Stock Portfolio Summary](#portfolio-summary).** That page's Total Current Amount is
> what these shares are shares *of*, and the price is rounded to four places before the
> units are applied on both pages. Had the two converted differently the percentages here
> would not have matched the amounts there, which is a worse failure than not converting
> at all — it would look right on each page and only disagree between them.

> Every rate a refresh could want is read **before** the first row of data, because the
> page converts inside its read loops and a second reader on the shared connection while
> the first is live is the one thing that connection will not stand.

> A price with **no currency** counts as AUD, which is what a blank has always meant on
> the purchase pages. A price in a currency with **no rate on record** is counted
> unconverted and the currency is **named in the note**, rather than being quietly folded
> in at face value — the one thing worse than an unconverted figure is an unconverted
> figure nobody knows about.

The note above the charts now reads *Unsold holdings only, valued in Australian Dollar*,
with the portfolio and Main Only qualifiers after it as before.

Because each ticker's allocation totals 100 within a type, and the shares themselves total 100,
a fully allocated portfolio produces pies that total 100 %. **Any shortfall is drawn as a grey
`(unallocated)` slice** rather than left out — a pie normalises to the sum of its slices, so
omitting the gap would silently inflate every other wedge.

### ETF/stock price rules

`ETF_Stocks_Price` maintains `TblETFStocksPrice`, which is keyed on `(Price_Date, Full_Ticker)` —
**one price per ticker per day**. That key makes Add an upsert: it updates the row when the
ticker and date already exist, and inserts otherwise. The page opens with a blank ticker and
loads nothing until one is picked, then shows that ticker's most recent 5 prices.

Prices arrive two ways:

| Route | Behaviour |
| --- | --- |
| **Manual** | Pick a date, a currency and type a price — numeric, not negative, at most 2 decimal places. |
| **Get Price for This Ticker** | The ticker chosen above. Enabled as soon as one is chosen. |
| **Get Latest Price** | Every ticker in `TblETFStocks`, in one pass. |

**Neither button asks whether Yahoo carries a ticker before trying.** `TblETFStocks` used to
hold an `In_YahooFinance` flag that gated both: the single-ticker button was greyed out with
*Not flagged as In Yahoo Finance* beside it, and the bulk run selected only flagged tickers.
That made sense while Yahoo was the only source — a holding Yahoo did not carry could not be
priced at all, and a disabled button said so before the attempt. **The ASX prices its own
listings now**, and between the two sources everything here is covered, so the flag had
nothing left to say and [has since been dropped from the table](#the-in-yahoo-finance-flag-and-why-it-is-gone)
altogether. A ticker neither source carries still fails, with a message naming both — which
tells you more than a greyed button did, because it says what was actually tried.

A grid at the top of the page lists **every** ticker in `TblETFStocks` with the currency and
latest stored price, whether that price was fetched or typed in; a ticker with no price
shows `-`. It refreshes after any add, update, delete or sync, so it never goes stale. Its
columns are `Full Ticker`, `Currency`, `Current Price`; the per-ticker grid below shows
`Price Date`, `Currency`, `Price`.

The bulk sync attempts each ticker independently — one failure does not abort the run. Results
are reported once at the end as *"n of m ticker(s) updated"*, with any failures listed, rather
than a dialog per ticker. Both buttons disable while it runs.

> **Both buttons were named after Yahoo** — *Sync all with Yahoo Finance* and *Sync with
> Yahoo Finance* — and neither name survived the page learning to ask the ASX as well. They
> are **Get Latest Price** (Alt+L) and **Get Price for This Ticker** (Alt+T), which say what
> the button is for rather than where it goes for it. The first rename also freed the **A**
> key: the old caption underlined the `a` of *all*, which **Add / Update** on the same form
> had already taken. Every button on the page now answers a key of its own.

#### Where a price comes from

**A holding on the ASX is priced by the ASX.** Anything else goes to Yahoo. The suffix
[ETF/Stock Setup](#etfstock-setup) builds into `Full_Ticker` is what decides it: a ticker
ending `.AX` is asked of the exchange, and `PMGOLD.AX` becomes plain `PMGOLD` to its API.

```
ASX, for a .AX ticker
https://asx.api.markitdigital.com/asx-research/1.0/companies/{CODE}/header
  priceLast                  ->  Price      the last traded price, rounded to 2 dp
  (nothing)                  ->  Price_Date today
  (nothing)                  ->  Currency   AUD

Yahoo, for everything else
https://query1.finance.yahoo.com/v8/finance/chart/{Full_Ticker}?interval=1d&range=5d
  regularMarketPrice  + regularMarketTime   ->  Price and Price_Date, where the
                                                quote carries a usable time
  indicators.quote[0].close + its timestamp ->  both, where it does not
  gmtoffset                                 ->  the exchange's distance from UTC,
                                                which the date is read through
  currency                                  ->  Currency, as quoted by the exchange
```

There is no JSON library in the project, so those fields are pulled out with regular
expressions rather than adding a dependency. An unknown ticker is reported as such — the ASX
answers **HTTP 400** for a code it does not list, Yahoo **404** — and network failures report
the underlying error.

**An ASX holding the exchange will not answer for falls through to Yahoo** rather than
failing outright, and only a ticker neither side carries fails. When that happens the
message names both, so it says what was actually tried:

> The ASX does not list the code ZZNOSUCH.  Yahoo Finance does not recognise the ticker
> ZZNOSUCH.AX.

##### Why the exchange, and not Yahoo

Because for one holding Yahoo is simply wrong, and for the rest it makes no difference.
`PMGOLD.AX` was being priced at **`17.94`** against the **`59.97`** the exchange was showing
at the same moment. Every other ASX holding came back **identical** from both:

| | ASX `priceLast` | Yahoo |
| --- | --- | --- |
| `PMGOLD.AX` | **59.97** | **17.94** |
| `A200.AX` | 144.90 | 144.90 |
| `BGBL.AX` | 86.75 | 86.75 |
| `BSUB.AX` | 25.59 | 25.59 |
| `DHHF.AX` | 41.63 | 41.63 |
| `JPEQ.AX` | 62.30 | 62.30 |
| `NDQ.AX` | 64.18 | 64.18 |
| `SEMI.AX` | 40.18 | 40.18 |
| `VHY.AX` | 82.48 | 82.48 |
| `VTEK.AX` | 69.33 | 69.33 |
| `VVLU.AX` | 80.30 | 80.30 |

So asking the exchange first costs nothing and takes away the question of whether Yahoo has
a given symbol right. It is also the source that **is** right by definition: the ASX is what
the holding trades on.

Two things the ASX payload does not carry, and what is recorded instead:

- **No timestamp of any kind.** Neither does any other endpoint on that API —
  `price-history`, `prices`, `intraday-prices` and `price-chart` are all 404, and
  `key-statistics` has only the previous close and distribution dates — so the day the price
  was traded on is found elsewhere. See [Dating an ASX price](#dating-an-asx-price) below.
  The table is keyed per day, so fetching twice in a trading day updates the row rather
  than adding a second.
- **No currency.** The ASX quotes in Australian dollars, so `AUD` is recorded outright
  rather than left for the fallback in [Currency on a price](#currency-on-a-price) to
  work out.

> `priceLast` comes back in full binary precision — `JPEQ` answers `62.300000000000004` —
> so it is rounded to the cent like every other price this page stores.

##### Dating an ASX price

An ASX price is stored against **the day it was last traded on**, not the day it was fetched.
It used to be dated **today**, which went wrong whenever the market was not open:

| Fetched | Price the ASX returns | Was dated | Now dated |
| --- | --- | --- | --- |
| Saturday or Sunday | Friday's last trade | Saturday / Sunday | **Friday** |
| a weekday before 10:00 Sydney time | the previous session's last trade | today | **the previous trading day** |
| an ASX public holiday | the session before it | the holiday | **the session before it** |

Each of those saved a copy of the previous close under a day the market never traded. Price
Chart and the pages that read the latest price got a duplicate point, and nothing worse, since
the figure itself was right.

The date now comes from two places, in order:

1. **Yahoo's trade time for the same listing.** The price stays the exchange's `priceLast`, but
   `ASX_Trade_Date` asks Yahoo's chart endpoint for `<code>.AX` and reads `regularMarketTime`,
   the epoch of the last trade, through the `gmtoffset` beside it. That is the same
   `Exchange_Day` reading a Yahoo price is dated by (see below). It is the actual date of the last
   trade, so weekends, holidays and before-the-open all come out right without the app knowing
   the ASX calendar. It costs one extra Yahoo request per ASX ticker.
2. **The calendar, when Yahoo has no time to give.** That is `PMGOLD.AX`, whose
   `regularMarketTime` is `0` (the same broken quote that keeps its price off Yahoo), or Yahoo
   being unreachable. `ASX_Session_Date` takes the time in Sydney, using the Windows zone
   *AUS Eastern Standard Time* with daylight saving, and works back to the last session:

   | Sydney time | Dated |
   | --- | --- |
   | a weekday from 10:00 | today |
   | a weekday before 10:00 | the weekday before (Monday → Friday) |
   | Saturday or Sunday | Friday |

   It knows nothing of public holidays, so a fetch on one is still dated that day. That only
   affects a ticker Yahoo cannot date, which is why it is the fallback and not the rule.

> The ASX and Yahoo both delay quotes by around 20 minutes, so in the first minutes after the
> open on a trading day the two can briefly disagree about whether today has traded yet. The
> date follows Yahoo's trade time, and the next fetch that day puts the row on the right day.

Rows already stored under a weekend or holiday date before this change are left as they are.
Each one is a copy of the close before it.

##### And why Yahoo's own price comes off the series

The Yahoo side matters for `GOOGL` and `SCHD`, and as the fallback for an ASX holding the
exchange will not answer for — so it had to stop reading the field that was wrong.

Yahoo's `meta` block carries a `regularMarketPrice`, and for most symbols that is the figure
to take. **For some it is simply wrong.** `PMGOLD.AX` answers `17.94` against a real price
near `60`, and the rest of its quote block says why:

| Field | `PMGOLD.AX` | a symbol Yahoo does quote |
| --- | --- | --- |
| `regularMarketPrice` | `17.94` | the last traded price |
| `regularMarketTime` | **`0`** | an epoch in the current session |
| `regularMarketVolume` | **`0`** | the day's volume |
| `regularMarketDayHigh` / `Low` | **`0`** | the day's range |
| `currency` | **`null`** | `AUD`, `USD`, ... |

All of that together is Yahoo saying **it holds no current quote for the symbol**, not that
the price is 17.94. The daily series in the same payload is perfectly good:

```
2026-09-30   59.47
2026-10-01   59.86
2026-10-02   null      <- today, which has not closed yet
```

So Yahoo answers in two places, and **a price is always taken together with the day it
belongs to** — never one from each:

| The quote carries | Then |
| --- | --- |
| a price **and** a `regularMarketTime` above zero | both come from the quote |
| no usable time (`regularMarketTime` is `0`) | both come from the series: the last bar that actually closed, and that bar's own day |

`regularMarketTime` is what tells the two apart, because the symbol whose quote price is
wrong is also the symbol that reports no time for it.

> **Taking one from each is a real bug, not a theoretical one.** The price came off the
> series and the date off the quote for a while, and on 8 October 2026 that filed **SCHD's
> 7 October close of 32.65 under the 8th**. The quote held the 8th's close of 33.15 with a
> timestamp to match; the series had the 8th's bar — an open of 32.67, a volume of 23.5
> million — but its close was still `null`, so walking back landed on the 7th. The two
> sources agree for most of the day and part company only between a close and Yahoo
> publishing that close into the series, which is exactly when a sync is likely.

The window is **five days** rather than one because the series is the fallback: a one-day
range holds a single bar, and that bar is empty until its day has closed.

> **The best Yahoo can do for `PMGOLD.AX` is its previous close.** It publishes no intraday
> series for the symbol either — `interval=1h`, `5m` and `1m` all come back with no points at
> all — and `v7/finance/quote`, which might carry a live figure, answers `401` without a
> crumb. That is why the exchange is asked first: the ASX has the last traded price, which
> is the figure that was wanted. The series is what the fallback rests on, and a previous
> close is a far better answer than a third of the value.

**A `regularMarketTime` of `0` is no timestamp, not midnight in 1970.** It used to be taken
at face value, so `PMGOLD.AX` was being filed under `19700101` as well as at the wrong price.
The date now falls through to the bar's own day when the quote carries no usable time, and
only then to today — so a symbol whose quote works files exactly where it always did.

**The date is the exchange's, not this machine's.** Which day a price belongs to is a
question about the market it traded on, so the epoch Yahoo returns is read through the
`gmtoffset` it returns beside it rather than through the local clock:

```
SCHD closes 16:00 EDT on 6 October        epoch 1791316800, gmtoffset -14400
  read in the exchange's timezone  ->  20261006
  read on an Australian clock      ->  20261007
```

It used to be the second of those, which filed **every US price a day late** — a close on
the 6th stored against the 7th, because 16:00 in New York is the following morning in
Sydney. An ASX holding is unaffected either way, since its exchange keeps the same time as
the machine: `A200.AX` dates to the same day under both readings.

> Without a `gmtoffset` to read it through there is nothing better than local time, which is
> what the fallback still does. The ASX side has no timestamp of its own and borrows Yahoo's
> for the same listing, falling back on the ASX calendar, as described under
> [Dating an ASX price](#dating-an-asx-price).

#### Currency on a price

Every price records the currency it is quoted in. A sync takes that straight from the exchange,
so an ASX ticker stores `AUD` and a US ticker stores `USD` without anyone choosing it. Manual
entry uses the **Currency** dropdown, which is filled from `TblCurrCode` and defaults to `AUD`
(`Fill_Curr` defaults to `IDR` for the accounting pages, so this page overrides it).

Two cases are worth knowing:

- **Yahoo returns a currency the database has never seen.** It is still what the price is quoted
  in, so it is stored as-is and *added to the dropdown* rather than dropped. Silently discarding
  it would leave the dropdown disagreeing with the stored row.
- **Yahoo returns no currency at all.** Rather than guess, the sync falls back to whatever that
  ticker was last priced in, and only then to `AUD`.

> Rows that predate the column were backfilled to `AUD`, then `GOOGL` — the one holding not
> quoted in Australian dollars — was corrected to `USD`, so the stored currencies now match the
> exchanges. Worth remembering when **adding a ticker quoted somewhere new**: a manually entered
> price takes whatever the dropdown is showing, and that defaults to `AUD`. A sync sets it from
> the exchange instead. Prices written before the column existed read back as null and display
> as `-`.

### ETF/stock investment rules

`ETF_Stocks_Investment` keeps track of the **cash sitting in each portfolio** — money paid in and
taken out, separate from what has been spent on securities. It writes two tables:

| Table | Holds |
| --- | --- |
| `TblETFStocksPortfolioInvestment` | Every movement, one row each, never amended. |
| `TblETFStocksPortfolio` | One running row per portfolio code: its currency, `Cash`, `Investment_Amount` and `Cash_In_USD` (moved by USD purchases and USD sales — see [Both pages move the portfolio's balance](#both-pages-move-the-portfolios-balance)). |

The grid shows the running rows **main portfolios first**, each group alphabetical within
itself, with `Portfolio` resolved from `TblETFStocksPortfolioCode` by matching
`Portfolio_Code`. The columns are **Portfolio Code, Portfolio, Currency, Cash, Cash in USD
and Investment Amount**. `Cash` and `Investment_Amount` follow the same rule as everywhere
else — a `$` for AUD and USD, bare otherwise, and a negative reads `-$1,234.56`.
**Cash in USD** is always US dollars whatever the portfolio is held in, so it always
carries a `$`; a `Null` reads `$0.00`. A code with no matching description shows `-`
rather than a blank.

`Is_Main` lives on `TblETFStocksPortfolioCode` rather than on the balances, so the two are
**joined purely to sort by it** — nothing is selected from the join, and `Portfolio_Code` is
the setup table's key, so no row can be doubled by it. A balance whose code was never set up
has no `Is_Main` to read and sorts with the non-main ones, which is where an unrecognised code
belongs.

The **Portfolio Code dropdown** in the entry area below reads the same way, so the two halves of
the page agree on what comes first. It needs no join for it: it is already reading
`TblETFStocksPortfolioCode`, the table `Is_Main` lives on, so it can say
`order by IIf(Is_Main = True, 0, 1), Portfolio_Code` plainly where the balance list has to join
to reach the same column.

> **The table has to join; the dropdown does not.** Everywhere else this application asks
> whether a code is main it writes `Portfolio_Code In (select Portfolio_Code from
> TblETFStocksPortfolioCode where Is_Main = True)`, and that form is fine in a `WHERE` clause.
> Inside an `IIf`, in an `ORDER BY`, Jet rejects it outright — *Syntax error in query
> expression* — because it will not take a subquery as an `IIf` argument. So the balance list,
> which reads `TblETFStocksPortfolio`, joins to reach `Is_Main` and sorts on
> `IIf(B.Is_Main = True, 0, 1)`. The dropdown reads the code table directly and needs none of
> that. The same sort, two different costs, decided by which table is already open.

> **It also changes what the page opens on.** The first entry is still the one selected, and the
> first entry is now a main portfolio rather than whichever code happened to sort first
> alphabetically — `B` instead of `AB` on the live data. Adding a movement is far more
> often about a main portfolio than a dormant one, so this is the better default, but it is
> a change in what a blind Add would have written.

Adding a movement takes a date, a portfolio code, a type, a currency and an amount. The chosen
code's `Description` is shown beside the dropdown, since a five-character code on its own is easy
to pick wrongly; a code with a blank description shows `-`. **The amount is
always positive; the sign lives in Investment Type** (`+` pays in, `-` takes out), which is why that
box uses the same digits-only keypress guard as every other amount field in the app. The entry is
appended to `TblETFStocksPortfolioInvestment`, and then:

- **The portfolio already exists** — `Cash` moves by the signed amount.
- **It does not** — a row is created with the chosen currency, `Cash` set to the signed amount and
  `Cash_In_USD` and `Investment_Amount` both set to `0`.

> `Investment_Amount` and `Cash_In_USD` are **not** touched by adding a movement. They only change
> through the edit panel (and, for `Cash_In_USD`, a USD purchase or sale — see
> [Both pages move the portfolio's balance](#both-pages-move-the-portfolios-balance)). Paying cash in
> does not by itself mean it has been invested.

Selecting a row in the grid reveals an edit panel for that portfolio's `Currency`, `Cash`,
**`Cash in USD`** and `Investment_Amount`, in that order. The three amounts are running balances
that can legitimately go negative, so they accept a leading minus that the shared numeric guard
would otherwise reject, and each allows at most 2 decimal places. **Update** writes all four back
to the row. Changing the `Currency` there does not convert anything — the figures are stored
exactly as typed.

Two things are worth knowing:

- **A movement whose currency disagrees with the portfolio is refused.** Adding a USD amount to an
  AUD balance would quietly corrupt the running total, so the entry is blocked with both currencies
  named rather than silently added.
- **A `-` on a portfolio that does not exist yet creates it with negative cash.** That is taken as a
  real state — money owed — rather than an error to reject.

There is no delete on this page. A movement, once recorded, stays; a balance is corrected through the
edit panel, which leaves the movement history intact.

### ETF/stock distribution and dividend rules

`ETF_Stocks_Distribution` records what a holding actually **paid** — distributions and dividends —
in `TblETFStocksDistributionDividend`, one row per payment.

The page is filtered rather than dated. Two dropdowns at the top choose a **Full Ticker** and a
**Portfolio**, and the table below shows that combination's payments **newest first** by `Pay_Date`.
The portfolio dropdown carries a description label, as everywhere else. There is no `All` option on
either filter, so the table always shows one ticker in one portfolio.

A second, independent set of inputs below the table is what actually writes:

| Field | Rule |
| --- | --- |
| `Pay_Date` | From the date picker, stored `yyyyMMdd`. The **Year** dropdown runs from two years back to **one year ahead** of today (2024–2027 in 2026), so a distribution announced ahead of its pay date, e.g. declared in December and paid in January, can be entered against the day it will actually be paid. It still opens on today's date. The extra year is added on this page only; the shared `Mdl1.Fill_Date` the other dated pages use still stops at the current year. |
| `Full_Ticker` | Dropdown from `TblETFStocks`. |
| `Portfolio_Code` | Dropdown from `TblETFStocksPortfolioCode`, with its `Description` beside it. |
| `Currency` | Dropdown from `TblCurrCode`, defaulting to `AUD`. |
| `Entitled_Unit` | Numeric, not negative, at most 4 decimal places. |
| `Amount_Per_Unit` | Numeric, not negative, at most 4 decimal places. |
| `Total_Amount` | Derived as `round(Entitled_Unit x Amount_Per_Unit, 2)` — **but editable**. In the payment's own `Currency`. |
| `Tax_Withheld` | The **Tax Withheld** box under Total Amount: tax deducted at source, e.g. US withholding on a US dividend. Numeric, not negative, at most 2 decimal places, the same filter as Total Amount. Starts at `0.00` and is never derived. |
| `Total_Amount_In_AUD` | The **Total Amount (AUD)** box under Tax Withheld: the payment in Australian dollars. Derived exactly like Total Amount, as `round(Entitled_Unit x Amount_Per_Unit, 2)`, **and editable** — for an AUD payment the two agree and nothing more is needed; for a payment in another currency the AUD figure is typed over it. Same numeric rules as Total Amount. Shown in the table as **Total Amount (AUD)**, after Total Amount. |
| `Is_Reinvested` | The **Reinvested** checkbox, for a payment taken as units rather than cash. Shown as **Reinvested** in the table too. |

**Total Amount and Total Amount (AUD) are derived but not locked.** Both are recomputed whenever
Entitled Unit or Amount Per Unit changes, and a figure typed over either stands until one of those
two changes again. That matters because a registry's rounding or a withholding deduction can leave
the paid total slightly off the product of the two, and because a payment in USD needs its AUD
figure entered by hand. **Changing Entitled Unit or Amount Per Unit overwrites both boxes**, so
type the AUD figure last. Tax Withheld is never touched by the recalculation.

> **Who reads them.** [Dividend history](#payments-are-taken-at-their-recorded-aud),
> [Dividend history calendar](#dividend-history-calendar) and the distribution defaults of
> [ETF/Stock Financial Year Reconciliation](#the-four-defaults-converted-into-the-chosen-currency)
> count every payment at `Total_Amount_In_AUD`, falling back on converting `Total_Amount` only for
> a row with nothing in it. The forecast calendar's recorded months still read `Total_Amount` in the holding's own
> currency, the currency its row is shown in. Nothing reads `Tax_Withheld` yet apart from this page.

> The rounding is `Math.Round`, which is **banker's rounding** — `round(12.345, 2)` gives `12.34`,
> not `12.35`. This is the same helper every other derived total in the app uses, so the behaviour
> is consistent across pages rather than correct in isolation.

Add, Update and Delete all work. The entry area defaults its ticker and portfolio to whatever the
filter is showing, and after a save the filter moves to the row just written — otherwise a payment
saved outside the current filter would vanish with no explanation. Clicking a row loads it for
editing; **Clear** abandons the edit and returns to entering a new payment.

Like the transaction tables, this one has **no primary key** — the same ticker can pay twice on one
date — so update and delete match on **all ten of the row's original column values**, re-read from
the table rather than taken from the display, and the form warns before touching more than one
identical row. A value that is empty (`Null`) is matched with `Is Null`, which is what lets a row
saved before `Tax_Withheld` existed still be found for update or delete.

#### Tax Withheld and Total Amount (AUD): the columns

Both were added to `TblETFStocksDistributionDividend` on 15 December 2026 as **`DECIMAL(22,2)`
through DDL**, the same type as `Total_Amount`, not DAO `CreateField`, which would give a BigInt
and round to whole dollars. They sit **immediately after `Total_Amount`**:

```
Pay_Date, Full_Ticker, Portfolio_Code, Currency, Entitled_Unit, Amount_Per_Unit,
Total_Amount, Tax_Withheld, Total_Amount_In_AUD, Is_Reinvested
```

`ALTER TABLE ADD COLUMN` can only append, so the position was then set through DAO
`OrdinalPosition` across **every** field, and read back from the OLE DB column schema to prove it
landed. Where the existing fields carry Access display properties (`ColumnOrder`, `ColumnWidth`,
`ColumnHidden`, as the live database's do), `Total_Amount`'s were copied onto both new fields, so
every field agrees and Access lays the datasheet out in table order. See
[Why a column can show first when it is stored last](#why-a-column-can-show-first-when-it-is-stored-last).

Existing rows:

| Column | Set to |
| --- | --- |
| `Total_Amount_In_AUD` | **`Total_Amount`**, on every existing row (26 in the live database). For an existing payment in another currency this is the foreign amount until corrected on this page |
| `Tax_Withheld` | left `Null` by the migration, then set to **`0`** on every existing row the same day (26 in the live database, only where still empty; a backup was taken first and removed once the change was confirmed). The page still reads an empty value as `0.00`, so a row from an older database is shown the same way |

The migration checked the row count and every existing value before and after, and that
`Total_Amount_In_AUD = Total_Amount` on every row. It was applied to the live database (with a
backup taken first, since removed), `Sample Database/`
and both copies under `bin/`.

> **This is a schema change, and this build needs it.** The page names both columns in its
> `SELECT`, so against a database without them it fails at the first read. An older build runs
> fine against a migrated database, since it never asks for them, so migrate the database
> before replacing the exe.

### Cost base adjustment

`ETF_Stocks_Cost_Base_Adjustment`, shown as **ETF/Stock Cost Base Adjustment** under `Process` ▸
ETF/Stock, records an adjustment to what a holding is treated as having cost in a given financial
year — the kind of thing a fund's annual tax statement hands you — and can then spread that
amount across the purchase lots the year rests on.

The page has two halves. The top one keeps records in `TblETFStocksCostBaseAdjustment`; the
bottom one applies an adjustment to `TblETFStocksPurchase`.

#### The stored adjustments

Three filters — Financial Year, Portfolio and Full Ticker, each with an `All` entry — narrow the
table above the entry area. The Portfolio filter lists **descriptions** but matches on the code
behind them. Below it, six inputs add, update and delete a record: Financial Year, Portfolio Code
(with its description beside it), Full Ticker, Currency, Adjustment Type (`+` or `-`) and
Adjustment.

`Adjustment` is stored **positive**; the direction lives in `Adjustment_Type`, so a negative
figure is refused with a message pointing at the type instead. The table has no key, so update
and delete match on all six columns — identical rows are indistinguishable and would be changed
together.

#### The lots an adjustment applies to

Choosing a **Financial Year**, **Portfolio Code** or **Full Ticker** in the entry area redraws a
second table listing the purchase lots that year's cost base rests on:

```
Trans_Date  <= the year's End_Date
Full_Ticker  = the chosen ticker
Portfolio_Code = the chosen portfolio
AND ( Is_Sold = False
      OR (Is_Sold = True AND Sold_Date BETWEEN the year's Start_Date AND End_Date) )
```

so it holds everything still held at the year's end plus anything sold **during** that year, and
excludes a lot bought after the year closed, one sold after it closed, and anything in another
portfolio.

> **The portfolio condition was not in the original specification.** Without it an adjustment
> entered against one portfolio would rewrite the cost base of the same ticker's lots in every
> other portfolio. Since the Portfolio Code dropdown is one of the three that redraw this table,
> scoping to it is what makes that dropdown mean anything.

| Column | Source |
| --- | --- |
| `Purchase Date` | `Trans_Date`, shown `dd-MMM-yyyy` |
| `Unit` | `Unit` |
| `Cost Base/Unit` | `Cost_Base`, with a dollar sign |
| `Total Cost Base` | `Total_Cost_Base`, with a dollar sign |
| `Real Total Cost Base` | `Real_Total_Cost_Base`, with a dollar sign |
| `Sold Date` | `Sold_Date`, `dd-MMM-yyyy`, blank while held |
| `Sale Id` | `Sale_Id`, blank while held |

**Total Unit** under the table adds up the `Unit` column, and **Calculated Cost Base/Unit** is
`Adjustment / Total Unit` to two decimal places. It is editable, so an awkward division can be
overridden. With no lots in range it reads `0` rather than dividing by zero.

#### Recalculate Cost Base

The button walks the listed lots and rewrites each one:

```
Cost_Base            = Cost_Base +/- Calculated Cost Base/Unit    (per Adjustment Type)
Total_Cost_Base      = round(Unit x new Cost_Base, 2) + Fee
Real_Total_Cost_Base = new Total_Cost_Base, unless it was already 0
```

The lot keeps its own `Fee` in the restated total, which is the same shape the total is given
everywhere else it is worked out — on entry, and when a part sale splits a lot. Ten units at
`5.00` with a `2.50` fee total `52.50`; add `2.50` a unit and they total `77.50`, not `75.00`.

A reinvested lot has a real cost of `0`, and **zero stays zero** — spreading an adjustment over it
would invent money that was never paid.

**The table above the button is deliberately left as it was.** Only the third table is re-read, so
the figures the adjustment started from stay on screen next to the figures it produced, and the two
can be compared line by line. Re-choosing the Financial Year, Portfolio Code or Full Ticker reloads
the middle table from the database and clears the result.

> **This rewrites stored purchases and cannot be undone.** The button says what it is about to do
> — the amount per unit, the direction, how many rows and which ticker and portfolio — and asks
> before doing it.
>
> **Pressing it a second time is refused.** Once an adjustment has been spread, the rows listed
> above are the before picture and no longer match what is stored, so applying them again would
> match nothing and quietly report no work done. The page says so instead, and points at the three
> dropdowns as the way to read the current figures. That guard is per-selection, not per-record:
> nothing marks a stored adjustment as having been applied, so re-selecting and pressing again
> **will** apply it a second time.

---

### Tax deductable interest

`Process` > ETF/Stock > ETF/Stock Tax Deductable Interest records what the borrowing behind
the portfolio cost, in `TblETFStocksTaxDeductableInterest` - **one row per month**. It joins
nothing: the interest is a cost of the portfolio as a whole rather than of any one ticker or
any one holding, so there is no `Full_Ticker` and no `Portfolio_Code` on it.

| Field | Type | Holds |
| --- | --- | --- |
| `Month` | Short Text(6) | `yyyyMM` |
| `Currency` | Short Text(3) | a code from [`TblCurrCode`](#reference-data) |
| `Interest` | Decimal(22,2) | what that month cost |

`Interest` is **`DECIMAL(22,2)` created through ACE DDL**, not DAO `CreateField`, which
silently produces a BigInt and would round it to whole dollars - the same reason the other
money tables are built that way. `Month` matches `TblMonthlyTrans.Trans_Month`, which is the
shape every other month in the database has.

> **`Month` and `Currency` are both reserved words in Access.** An unbracketed one fails with
> a bare "syntax error in INSERT INTO statement" that names nothing, so every column here is
> bracketed rather than only the ones that have to be - the rule `TblProperty` is already
> written under. A `SELECT` gets away with it; an `INSERT` does not, which is exactly the
> sort of difference that only shows up once a page is in use.

The list runs **newest month first**, read back as `MMM-yyyy`. `Month` is stored `yyyyMM`, so
a plain string sort is the same as a date sort. The amount carries a `$` with thousands
grouped to two places.

#### The financial year filter, and the three totals

A **Financial Year** dropdown above the list narrows it to one year, newest-closing first
with `All` at the top, the same shape the [dividend history](#dividend-history) filter has.
Under the list sit three totals. **Total Interest** is the Interest column of whatever is
showing, added straight down — so picking a year gives the figure the year is actually
claimed on.

**Total Tax Deductable Interest** is what the deduction on it is worth. Deductible interest
comes off income before tax, so it saves whatever that income would have been taxed at:

```
Total Tax Deductable Interest  =  Total Interest  x  sum(Allocation x Tax_Rate)
```

over the bands in `TblTaxAllocation`. That multiplier is the same one the
[before tax calculator](#the-before-tax-interest-calculator) inverts and the
[tax deductable calculator](#the-tax-deductable-interest-calculator) subtracts — one figure
standing for the whole split, because what the bands take between them does not depend on
the amount. The bands come from [Tax Allocation Setup](#tax-allocation-setup) and are read
afresh each time the list is drawn, so a rate changed there shows here without reopening.

The note beside the totals says what the multiplier came to — *the deduction is worth 28.75 %
of it, from Tax Allocation Setup* — since a figure derived from a table on another page is
otherwise impossible to check from here.

> **With no bands on file it reads `-`, not zero.** An empty `TblTaxAllocation` means nobody
> has said what the income is taxed at, which is not the same as saying the deduction is
> worth nothing, and the note says which it is.

> A band taxed at **0 %** contributes nothing to the multiplier, so removing it changes the
> figure not at all — while shrinking a *taxed* band lowers it. That is the arithmetic
> working, not a filter being applied: an untaxed slice of income saves no tax when a
> deduction is set against it.

**Total Real Interest** is the third, and the one the page is really for:

```
Total Real Interest  =  Total Interest  -  Total Tax Deductable Interest
```

What the borrowing cost, less what the deduction gives back — so what it cost after tax. The
three read down as one sentence: paid, reclaimed, borne. On the figures above, $1,000.00 paid
with the deduction worth $287.50 really cost **$712.50**; drop the first band's allocation
from 60 % to 40 % and the same $1,000.00 costs $777.50 instead, because less of it is being
set against taxed income.

It reads `-` whenever the deduction does. An empty `TblTaxAllocation` leaves the relief
unknown, and showing the interest unchanged would be the positive claim that there is no
relief, which is not what an empty table says.

The year is stored as two `yyyyMMdd` dates and a month here is `yyyyMM`, so the filter is the
first six characters of each:

```
where [Month] >= <Start_Date first 6> and [Month] <= <End_Date first 6>
```

An Australian year running `01-Jul-2025` to `30-Jun-2026` therefore covers `202507` through
`202606`, **both end months included** - which is the part worth checking, since a year
boundary that is off by one month moves a whole month of interest into the wrong claim.

A year with **no dates set up** narrows nothing rather than hiding everything, and the note
line says so. Otherwise the note names the year and the months it spans, so a short list is
explainable rather than mysterious.

The entry area is a month and a year dropdown opening on **the month just gone**, a currency
dropdown opening on `AUD`, and the amount. A record is identified by **its month alone**: Add
refuses a month that already has a figure, Update refuses to move one onto a month that does,
and Delete asks first.

---

### Financial year reconciliation

`ETF_Stocks_FY_Reconciliation` reads `TblETFStocksFinancialYear` back out: a **Financial Year**
dropdown listing `TblFinancialYear.Name` newest-closing first, plus the **Portfolio** dropdown and
**Main Only** checkbox the other ETF pages use, and a table of the matching rows.

The year dropdown has **no `All` option** — a reconciliation is read one year at a time — and it
selects the most recently closing year when the page opens. Sixteen of the table's twenty columns
are shown; `Investment`, `Sold_Amount`, `Investment_Loan_Interest` and `Tax` are stored but not
displayed.

Six columns are coloured **red below zero and green above it**, zero left alone: both profit/loss
figures, both percentages, and both capital gains. The plain money columns are never coloured.

Each row carries its own `Currency`, shown as the third column and driving the `$` on every money
column beside it — a row left without one displays `-` and its amounts stay bare, the same rule the
other ETF pages follow.

#### Entering a reconciliation

Below the table an entry section adds, updates and deletes rows. **`Financial_Year` and
`Portfolio_Code` together identify a reconciliation** — one per portfolio per year — so Add refuses
a pair that already exists, and Update and Delete match on that pair. Clicking a row in the table
loads it back exactly as stored, without re-deriving anything.

**The Portfolio Code dropdown opens on `B`**, the main portfolio, rather than on whichever
code sorts first. That used to be `AB` — a dormant portfolio — so a reconciliation
entered without touching the dropdown went against the wrong one. The **Currency** box
beside it has always worked this way, naming `AUD` and falling back to the first item only
if it is not on the list; the code now does the same, falling back the same way.

> The **Financial Year** box above it still takes the first item, which is deliberate: the
> list is ordered newest-closing first, so that is the current year rather than an
> accident of sorting.

> [ETF/Stock Cost Base Adjustment](#cost-base-adjustment) still opens its own Portfolio
> Code dropdown on whichever code sorts first, for the same reason this one used to.
> [ETF/Stock Investment](#etfstock-investment-rules) does not — it orders main portfolios
> ahead of the rest, so its first entry is already a main one.

Choosing a year or a portfolio pulls a default for almost every figure out of the rest of the
database, all of them still editable afterwards:

| Field | Default |
| --- | --- |
| `Previous_Investment` | The preceding year's **closing position** for the same code: its `Ending_Investment` **plus** its `Total_DistributionDividend_Reinvested` — from the year whose `End_Date` falls latest before this one starts. `0` when there is none — see below. |
| `Investment` | Money **in, less money out, less what is still cash, plus what the year's sales brought in**: `SUM(Amount)` from `TblETFStocksPortfolioInvestment` inside the year where `Investment_Type` is `+`, less `SUM(Amount)` where it is `-`, less the portfolio's `Cash`, plus `SUM(Selling_Total_Amount)` from `TblETFStocksSale` inside the year — see below. |
| `Sold_Amount` | What the holdings the year's **sales** closed had **originally cost**: the sales dated inside the year are found first, then `SUM(Original_Total_Cost_Base)` over the `TblETFStocksPurchase` lots carrying their `Sale_Id` — see below. |
| `Ending_Investment` | `Previous_Investment + Investment - Sold_Amount`. |
| `On_Paper_Ending_Value` | Each still-open ticker's units, **bought on or before the year closed**, times the price below, **converted into the entry's Currency** — see below. |
| `Total_DistributionDividend` and its reinvested / not-reinvested split | `SUM(Total_Amount_In_AUD)` from distributions inside the year (the AUD recorded against each payment), **converted into the entry's Currency** when that is not AUD — see below. |
| `Capital_Gains`, `Real_Capital_Gains` | `SUM` of the two profit columns on sales inside the year. |
| `Investment_Loan_Interest`, `Tax` | `0` — nothing in the database records them. |

**Sold Amount is what the holdings the year's sales closed originally cost.** The sum is
taken in two steps, because the figure lives in a different table from the event that
triggers it. The sales dated inside the year are found first; then the purchase lots each
of those sales closed are added up, at what they originally cost:

```
Sold_Amount = SUM( TblETFStocksPurchase.Original_Total_Cost_Base )

over the lots whose Sale_Id is one of

    SELECT Sale_Id FROM TblETFStocksSale
    WHERE  Portfolio_Code = the chosen portfolio
      AND  Trans_Date falls inside the chosen financial year
      AND  Sale_Id <> ''
    GROUP BY Sale_Id
```

`Sale_Id` is the join. A sale writes its id onto every purchase lot it closes, so the lots
carrying an id are exactly the holdings that left the portfolio, and what they originally
cost is what left the investment with them.

> **The subquery insists on an id that is actually filled in.** A lot still held carries
> `Null` in `Sale_Id`, and `Null` never matches anything, so unsold holdings fall out on
> their own. A *blank* would not: it would match the next blank and sweep every such lot
> into the total. `Sale_Id <> ''` closes that off. Nothing in the database carries a blank
> there today — the guard is there so nothing ever has to.

Two earlier rules read the figure elsewhere. The first was `SUM(Real_Total_Cost_Base)` over
the purchases marked sold inside the year; the second was
`SUM(Selling_Total_Amount - Profit_Or_Loss_On_Paper)` over the sales themselves — the
proceeds less what the sale made over its cost base, which is the cost base arrived at by
subtraction. All three circle the same money, and they do **not** always agree:
`Original_Total_Cost_Base` is what the lot cost when it was bought, while `Cost_Base` and
everything derived from it carry any **cost base adjustment** recorded against the ticker
since. On the `OE` portfolio for 2026-2027 the subtraction gave **114.01** and the lots
gave **113.01**; the dollar between them was the `+1.00` adjustment held in
`TblETFStocksCostBaseAdjustment` for `NDQ.AX`, spread across the three parcels that sale
closed.

> That example is **history on two counts**: `OE` was renamed `E` when the portfolio codes
> were shortened, and the `NDQ.AX` sale it is drawn from has since been deleted —
> `TblETFStocksSale` is empty. The arithmetic is kept because it is the clearest
> illustration of why the three rules disagree, not because those rows are still there.

Like the other defaults on this side of the entry area, it is **not converted** into the
entry's currency.

**Last year's reinvested distributions are added in.** Reinvested income bought units, so it is
invested money from the moment it was paid — but it never passed through the portfolio as a
deposit, so `Investment` never counted it and `Ending_Investment` does not carry it. The year
therefore has to open on the two together:

```
Previous_Investment = TblETFStocksFinancialYear.Ending_Investment
                    + TblETFStocksFinancialYear.Total_DistributionDividend_Reinvested

both read from the preceding financial year, for the same Portfolio_Code
```

Opening on `Ending_Investment` alone started every year short by whatever the one before it had
reinvested, and the shortfall **compounded**: the understated close became the next year's
understated open, and the gap grew with each year that reinvested anything. A year that
reinvested nothing opens exactly where it used to, so nothing already reconciled changes
unless it had reinvested distributions to begin with.

> Both figures come off the **one stored row**, so they are in the one currency and can be added
> without asking what that currency is. A row written before the reinvested column existed holds
> `Null` there, which counts as nothing rather than breaking the sum. And the default is only a
> default — it stays editable like every other box, and a row loaded from the table still shows
> the `Previous_Investment` that was **stored** with it rather than one worked out afresh.

**The portfolio's `Cash` is subtracted.** Money paid in is not all of it invested: whatever is
still sitting as cash has not bought anything, and this figure is meant to be what actually went
into holdings.

```
Investment = money in
           - money out
           - Cash
           + what the year's sales brought in

money in   = SUM(Amount) from TblETFStocksPortfolioInvestment, Investment_Type '+'
money out  = SUM(Amount) from TblETFStocksPortfolioInvestment, Investment_Type '-'
             both inside the financial year, for the same Portfolio_Code
Cash       = TblETFStocksPortfolio.Cash for that Portfolio_Code
sales      = SUM(Selling_Total_Amount) from TblETFStocksSale,
             Trans_Date inside the financial year, same Portfolio_Code
```

Two things follow from where `Cash` lives:

- **It is a running figure, not a per-year one.** `TblETFStocksPortfolio` keeps one row per
  portfolio code with no date on it, so what is subtracted is the cash **as things stand**,
  whichever financial year is selected. Reconciling a closed year today uses today's cash balance,
  not the cash as it was when that year ended.
- **A portfolio with no row there loses nothing**, since there is no cash figure to take off.

The result is **not clamped at zero**: more cash than was paid in during the year gives a negative
default, the same way a year of withdrawals alone does. Like every figure in this section it stays
editable, so it can be typed over.

> The page used to carry a note beside the box reading *"Please minus any amount in cash"*. The
> subtraction is done for you now, so that note is gone — leaving it would have asked for the
> deduction to be made twice.

> `Amount` on a portfolio movement is **always stored positive**, with the direction held in
> `Investment_Type`, so the two signs must be summed apart and subtracted. Adding the column
> outright would count a withdrawal as money going in. A year of withdrawals alone gives a
> negative `Investment`, which then carries into `Ending_Investment`.

**What the year's sales brought in is added back, because a sale is otherwise counted against
the year twice.** Selling a holding is recorded on both sides of the reconciliation:

- the proceeds leave the portfolio as a **withdrawal** in `TblETFStocksPortfolioInvestment`,
  pulling `Investment` down;
- and the cost of the lots that sale closed leaves again through **`Sold_Amount`**, which
  `Ending_Investment` subtracts in its own right.

Only the second of those belongs to this page. `+ SUM(Selling_Total_Amount)` cancels the
first, so a sale costs the year its holdings' cost base and nothing more.

> **It shows up the moment anything is sold.** On the `OE` portfolio for 2026-2027 — now
> `E`, and the sale since deleted — 115.00 was paid in and a parcel of `NDQ.AX` was sold
> for 119.61, the proceeds written out as a withdrawal. `Investment` read **-4.61** and
> `Ending_Investment` **-117.62**: the one sale charged to the year on both sides. With the
> fourth term it reads **115.00** and the year closes on **1.99**, which is the 113.01 those
> lots cost taken off the 115.00 that went in.

> A year in which nothing was sold is **unchanged** — the term is `0`, which is every
> portfolio and year in the database today, the sale that made `OE` the exception having
> been deleted since.

`On_Paper_Ending_Value` looks for a price in three places, in order, and stops at the first that
has one:

1. the **latest price inside the financial year**;
2. failing that, the **last price before** the year started;
3. failing that, the **first price after** the year ended.

A ticker never priced at all contributes nothing rather than being guessed at. The fallback matters
because a holding bought late, or one whose prices were only recorded later, would otherwise be
valued at zero and drag the whole figure down.

##### The four defaults converted into the chosen Currency

`On_Paper_Ending_Value`, `Total_DistributionDividend`, `DistributionDividend_Reinvested` and
`DistributionDividend_Not_Reinvested` are **converted into whatever the entry's Currency dropdown
shows** before they are placed in their boxes. A portfolio can hold an AUD ticker and a USD one,
and be paid dividends in both; adding those up as they stand gives a figure in neither currency.

- **On paper ending value** — each ticker's `units x price` is converted out of **the currency its
  price is quoted in** (`TblETFStocksPrice.Currency`, the price row that was picked) and only then
  added to the others.
- **The three distribution figures** — each payment counts at its **`Total_Amount_In_AUD`**, the
  AUD amount recorded against it as **Total Amount (AUD)** on
  [ETF/Stock Distribution/Dividend](#etfstock-distribution-and-dividend-rules), not at its
  `Total_Amount` re-converted. So a USD dividend counts at the AUD that actually arrived. The AUD
  sum is then converted into the chosen Currency **only if that is not AUD**; with the dropdown on
  `AUD` (the default) the figure goes into the box exactly as recorded. A payment with nothing in
  `Total_Amount_In_AUD` falls back on its `Total_Amount`, converted out of its own `Currency` the
  way every payment used to be, so it is never read as nil. Both parts come from one read grouped
  by `Currency` (`IIf(IsNull(Total_Amount_In_AUD), ...)`), closed before any rate is looked up.

The conversion goes through the rupiah, since `TblCurrRate` holds IDR per one unit:

```
amount in chosen currency = amount x rate(from) / rate(chosen)
```

**The rate is the one for the month the financial year closes** (`End_Date`), because these figures
describe where the portfolio stood at the year end. `Mdl1.GetCurrRate` uses the latest rate in that
month, then falls back to the nearest one before it, then the nearest one after it — so a year still
in progress uses the latest rate on record. A price or payment with no currency recorded is taken as
`AUD`, the same rule the other ETF pages follow, and a figure already in the chosen currency is left
as it is.

**A currency with no rate at all in `TblCurrRate`** is left unconverted rather than silently treated
as one-for-one, and named in the note line under the filters: *no currency rate on record for …,
entry defaults left unconverted*.

**Changing the Currency dropdown re-derives those four boxes** in the new currency — but only while
a new entry is being made. On a row loaded from the table the stored figures stand, and changing its
currency is taken as correcting the label rather than asking for new figures; press **Clear** first
to get the defaults recalculated. The other defaults (`Previous_Investment`, `Investment`,
`Sold_Amount`, the capital gains) are not converted.

The rest are derived and re-derive as their inputs change: **Unrealised Profit/Loss** is
`On_Paper_Ending_Value - Ending_Investment`, and the three percentages divide by
`Ending_Investment`. **Realised Profit/Loss** is what the year actually returned:

```
Realised Profit/Loss = Distribution/Dividend
                     + Capital Gains
                     - Investment Loan Interest
                     - Tax
```

**The capital gains it adds are the `Capital Gains` box, not `Real Capital Gains`.** The two
sit next to each other and both default from sales inside the year, so it is worth being
plain about which one feeds this figure: editing **Capital Gains** moves Realised
Profit/Loss, and editing **Real Capital Gains** does not. Real Capital Gains is still
recorded, and still shown on [Financial year historical](#financial-year-historical) as a
total of its own; it simply no longer feeds this one.

> Every derived box stays editable, and a typed figure stands **until something it depends on
> changes again** — editing Ending Investment then changing Investment replaces it, the same rule
> the Distribution page uses for its total. The chain only ever runs one way, so nothing loops.
>
> A percentage whose `Ending_Investment` is not above zero reports `0` rather than being left
> undefined, and the minus key is accepted here because a loss, a capital loss or a negative
> percentage is a legitimate result.

### Financial year historical

`ETF_Stocks_FY_Historical`, shown as **ETF/Stock Financial Year Historical** under `Inquiry` ▸
ETF/Stock, is the read-only companion to
[ETF/Stock Financial Year Reconciliation](#financial-year-reconciliation). It shows what is
already stored in `TblETFStocksFinancialYear` and never writes: no entry section, no defaults,
no recalculation chain.

| Filter | Comes from | Default |
| --- | --- | --- |
| Financial Year | `TblFinancialYear.Name`, newest closing year first | the most recently closed year |
| Portfolio | `All`, then `TblETFStocksPortfolioCode.Description` | `All` |
| Main Only | tick box | **ticked** |

There is deliberately **no "All" on Financial Year**. A row is one portfolio's result for one
year, so stacking several years into one table would list the same portfolio more than once and
the totals underneath would double-count it.

The page **opens with Main Only ticked**, as does every other page carrying that box — Portfolio
Summary, Portfolio Diversification, Dividend History and Financial Year Reconciliation. So the
first table drawn already covers main portfolios only, and the Portfolio dropdown already omits
the non-main ones.

`Main Only` narrows the Portfolio list itself, so a non-main portfolio cannot be left selected
while it is ticked — otherwise the page would show an empty table with nothing to explain it.
On `All`, `Main Only` still applies, and a row carrying no portfolio code belongs to no main
portfolio, so it drops out with the rest.

#### The table

The same sixteen columns as the reconciliation page, in the same order, with the same
formatting and the same red/green rules — negative red, positive green, zero left alone on
Unrealised Profit/Loss, Percentage Unrealised Profit/Loss, Capital Gains, Real Capital
Gains, Realised Profit/Loss and Percentage Realised Profit/Loss. Rows are ordered by portfolio code.

#### The totals

Fourteen figures sit under the table, in two columns of seven. **They appear only while Portfolio is
`All`** — choosing one portfolio puts them away rather than repeating that portfolio's own row
back at the reader.

| Label | How it is worked out | Coloured |
| --- | --- | --- |
| Total Ending Investment | sum of `Ending Investment` | no |
| Total On Paper Ending Value | sum of `On Paper Ending Value` | no |
| Total Unrealised Profit/Loss | sum of `Unrealised Profit/Loss` | yes |
| Percentage Total Unrealised Profit/Loss | `Total Unrealised Profit/Loss` ÷ `Total Ending Investment` × 100, or 0 when the investment is not above zero | yes |
| Total Distribution/Dividend | sum of `Distribution/Dividend` | no |
| Total Distribution/Dividend Yield | `Total Distribution/Dividend` ÷ `Total Ending Investment` × 100, or 0 | no |
| Total Distribution/Dividend Reinvested | sum of `Distribution/Dividend Reinvested` | no |
| Total Distribution/Dividend Not Reinvested | sum of `Distribution/Dividend Not Reinvested` | no |
| Total Capital Gains | sum of `Capital Gains` | no |
| Total Real Capital Gains | sum of `Real Capital Gains` | no |
| Total Realised Profit/Loss | sum of `Realised Profit/Loss` | yes |
| Percentage Realised Profit/Loss | `Total Realised Profit/Loss` ÷ `Total Ending Investment` × 100, or 0 | yes |
| EOFY Profit/Loss Including Unrealised (Minus Reinvested) | `Total Unrealised Profit/Loss` + `Total Realised Profit/Loss` - `Total Distribution/Dividend Reinvested` — see below | yes |
| Percentage EOFY Profit/Loss Including Unrealised (Minus Reinvested) | `EOFY Profit/Loss Including Unrealised (Minus Reinvested)` ÷ `Total Ending Investment` × 100 when the investment is above zero, and 0 otherwise | yes |

Every percentage divides by **Total Ending Investment**, including the ones that measure real
rather than on-paper results, and each guards its own divide-by-zero.

**The last two read the year whole.** Every other total on the page reports one side of it or
the other: what the holdings are worth over what they cost, or what was actually banked.
**EOFY Profit/Loss Including Unrealised (Minus Reinvested)** brings the two together, so a year that gave back on
paper what it made in the hand shows as the wash it was:

```
EOFY = Total Unrealised Profit/Loss
     + Total Realised Profit/Loss
     - Total Distribution/Dividend Reinvested
```

> **Why the reinvested distributions come back off.** As a rule the two sides are not the same
> money twice: `Unrealised_Profit_Or_Loss` is the gain still sitting inside holdings that have not
> been sold, measured at the year's closing prices, and `Realised_Profit_Or_Loss` is what came out of
> the ones that were — distributions received, gains realised on sale, less loan interest and
> tax. A holding leaves the first figure at the moment it enters the second.
>
> **Reinvested distributions are the exception.** They are inside `Realised_Profit_Or_Loss` already,
> as income received. They are also inside `Unrealised_Profit_Or_Loss`, because the units they
> bought are valued in `On_Paper_Ending_Value` while their cost never reached
> `Ending_Investment` — reinvestment is not a deposit, so `Investment` never saw it. Adding the
> two sides outright would count every reinvested dollar as income **and** as unrealised gain;
> taking it off once leaves it counted once.

A year that reinvested nothing is therefore the plain sum of the two sides, exactly as it would
have read without the subtraction, and a row written before the reinvested column existed holds
`Null` there, which counts as nothing rather than breaking the sum. A year whose reinvested
total is larger than what the two sides made between them comes out **negative**, which is the
answer rather than a fault in it.

Its percentage follows the same rule as the others and divides by **Total Ending Investment**,
which is what was carried through the year to earn both halves. With nothing invested there is
nothing to measure the result against, so it reads `0.00 %` rather than an infinity — while the
amount above it still shows whatever the year came to.

Amounts carry a dollar sign only when the rows that fed the total all share one dollar currency
(AUD or USD). A selection spanning AUD and USD totals to a number that is in neither, so it is
shown bare rather than labelled with a currency it is not in — and a selection with no rows at
all has no currency to name, so its zeros are bare too.

> This page still works that way. [Portfolio summary](#portfolio-summary) and
> [Dividend history](#dividend-history) no longer do — they convert everything to AUD instead,
> which is the better answer to the same problem and the one to copy if this page is ever
> given the same treatment.

#### Generate Excel

Writes what is on screen to a `.xlsx` — the filters, the note, the fourteen totals (only when they
are showing), then the table. The file is named:

```
ETF_Stocks_FY_Historical _ yyyyMMddHHmmss _ <Financial Year> _ <Portfolio> _ <Yes|No for Main Only> .xlsx
```

for example `ETF_Stocks_FY_Historical_20260905143012_2025-2026_All_No.xlsx`. Every cell is written as text for the reason
given under [Portfolio summary](#portfolio-summary): left to itself Excel re-reads the values and
throws away the formatting on screen, so `-$489.75` comes back as a red `($489.75)` and
`4.10 %` turns into a fraction.

#### Generate to Google Drive

Beside it sits **Generate to Google Drive**, which builds the same workbook and uploads it as a
Google Sheet instead of saving it locally. The mechanics are the ones set out under
[Generate to Google Drive](#generate-to-google-drive) — signed in from scratch each click, the
named Sheet looked up and rewritten rather than duplicated. What is this page's own is **how the
Sheet is named**:

```
<FinancialHistoricalYearPrefixGoogleSheetName> + " " + <Financial Year>
```

so with the setting left empty and `2025-2026` on screen the Sheet is **Financial Balance ETFs or
Stocks Financial Year Historical 2025-2026**. The setting holds the **prefix only**; the year on
screen is joined to it with a single space, and the prefix is trimmed first so a setting typed
with a trailing space cannot produce a double one.

**One Sheet per financial year, not one for the page.** The other two exporting pages keep a
single file each and rewrite it, because what they show moves as figures are entered. A closed
financial year is a record: rewriting last year's Sheet with this year's figures would destroy
it. Changing the dropdown therefore changes which Sheet is written — the page's own
[remembered ids](#one-sheet-per-name-reused) are keyed by name, so each year gets its own line and its own
file without anything extra.

The export is **one tab**, named `FY Historical`. There is no second view of a financial year to
put on a tab of its own, so the per-tab behaviour the other two pages have does not arise here.

**A year has to be chosen.** With no financial year set up the dropdown is empty, and the button
says so rather than uploading to a Sheet named after the prefix alone — which would be one file
collecting every year in turn, each run overwriting the last.

---

### Dividend history

`ETF_Stocks_Dividend_History` answers "what have the holdings paid, and what is tied up in them",
with every amount on it in **Australian Dollar** — see
[Every figure is in Australian Dollar, currency by currency](#every-figure-is-in-australian-dollar-currency-by-currency).
It shares the **Portfolio** dropdown and **Main Only** checkbox with the portfolio summary —
descriptions shown, codes filtered on, Main Only ticked when the page opens and narrowing the
dropdown as well as the data — and adds a **Financial Year** dropdown listing
`TblFinancialYear.Name` newest-closing first, plus `All`.

The **Full Ticker** dropdown chooses between two tables, the same way the portfolio summary does:

| Full Ticker | Table |
| --- | --- |
| `All` | One row per portfolio and ticker: `Investment`, `Total`, `Yield`, `Total Reinvested`, `Total Not Reinvested`. |
| a ticker | Every payment for it, newest first, with `Amount`, `Amount Reinvested` and `Amount Not Reinvested`. |

#### The purchases decide the rows

The table is built from `TblETFStocksPurchase` first, grouped by `Portfolio_Code` and `Full_Ticker`;
every pair it finds becomes a row. `TblETFStocksSale` and `TblETFStocksDistributionDividend` are then
read the same way and matched onto those rows.

| Read | From | Filtered on | Grouped by |
| --- | --- | --- | --- |
| what was paid for the holding | `TblETFStocksPurchase` | `Portfolio_Code`, `Full_Ticker`, `Trans_Date` | `Portfolio_Code`, `Full_Ticker` |
| what selling has returned | `TblETFStocksSale` | the same three | the same two |
| what it has paid out | `TblETFStocksDistributionDividend` | `Portfolio_Code`, `Full_Ticker`, `Pay_Date` | the same two |

Each filter drops out when its dropdown reads `All`.

**A holding that has never paid anything still appears**, showing what is in it against a nil return
and a `0.00 %` yield — which is the point of driving the table this way: a holding earning nothing is
exactly the thing worth seeing. Conversely a payment recorded against a ticker with no purchase in
the selection has nothing to sit against, and is passed over rather than becoming a row with no cost
whose yield would read as though the money had been free.

#### The financial year is a cut-off, not a window

Picking a financial year counts **everything up to that year's `End_Date`** rather than only what
falls inside it — `Trans_Date <= End_Date` on the two transaction tables, `Pay_Date <= End_Date` on
the payments. Every figure then reads as *where this holding stood on that date*, which is the only
basis on which `Investment` and `Total` can be compared: money put in three years ago is still in the
holding today, so counting it against a single year's payments alone would report a yield several
times too high. All the dates are stored `yyyyMMdd`, so a plain string comparison *is* a date
comparison, and `All` applies no cut-off at all.

The per-payment table keeps the older rule and brackets `Pay_Date` between `Start_Date` and
`End_Date`, since there each row *is* a payment and the question is which of them fall in the year.
The note line under the filters says which of the two rules is in force.

#### The columns

There is **no `Currency` column** in either table. Every amount on the page is converted to AUD
before it is shown, so a column naming the currency would only repeat what the line above the table
already says. The summary table reads **Full Ticker, Portfolio Code, Investment, Total, Yield, Total
Reinvested, Total Not Reinvested**; the per-payment table reads **Pay Date, Portfolio Code, Amount,
Amount Reinvested, Amount Not Reinvested**. A holding is grouped by portfolio and ticker alone, so a
payment entered in the wrong currency cannot split one holding into two rows — each row is
converted out of its own currency as it is added in. The Excel and Google Drive exports copy the
grid's columns as they are, so they lose the column too.

`Investment` is the **money actually put in and not yet taken back out**:

```
Investment = SUM(Real_Total_Cost_Base) from TblETFStocksPurchase  up to the cut-off
           - SUM(Selling_Total_Amount) from TblETFStocksSale      up to the cut-off
```

It is a **cost** figure, not a market valuation — no price is consulted, and the page never reads
`TblETFStocksPrice`. `Real_Total_Cost_Base` is `0` on a reinvested purchase, so units that arrived as
a DRIP add no cost, which is the point of using that field rather than `Total_Cost_Base`.

> Proceeds can exceed cost, so `Investment` can legitimately go **negative** — a holding bought for
> `100.00` and sold for `150.00` reads `-$50.00`. Since the yield rule only divides when `Investment`
> is above zero, such a row shows `0.00 %` rather than a negative yield.

`Yield` sits directly after `Total` and measures the payments against the holding —
`Total / Investment x 100`, or `0` when `Investment` is not above zero.

The reinvested split is a single `Sum(IIf(...))` pass rather than three queries. In the per-payment
table a payment is either reinvested or it is not, so its amount lands in one of those two columns
and the other reads zero.

#### The totals underneath

Totals sit under whichever table is showing, in five fixed slots filled from the top so neither view
leaves a gap and the two sets can never appear at once:

| Slot | Summary view | Payment view |
| --- | --- | --- |
| 1 | `Grand Total Investment` | `Total Investment` |
| 2 | `Grand Total` | `Total Amount` |
| 3 | `Yield` | `Yield` |
| 4 | `Grand Total Reinvested` | `Total Amount Reinvested` |
| 5 | `Grand Total Not Reinvested` | `Total Amount Not Reinvested` |

In the summary view each is **the column above it added straight down**, so what is under the table
and what is in it can never disagree. `Yield` is worked out from the two grand totals rather than by
averaging the per-row yields, which would weigh a small holding the same as a large one.

Worked through on seeded data, with the year closing `30-Jun-2025` and both portfolios in scope.
`VGS.AX` was bought in USD, and is shown at a one-for-one rate so the conversion does not obscure what the example is
about:

| Full Ticker | Portfolio Code | Investment | Total | Yield | Total Reinvested | Total Not Reinvested |
| --- | --- | --- | --- | --- | --- | --- |
| VAS.AX | MAIN | `$1,200.00` | `$80.00` | `6.67 %` | `$30.00` | `$50.00` |
| VAS.AX | SUPER | `$2,000.00` | `$80.00` | `4.00 %` | `$0.00` | `$80.00` |
| VGS.AX | MAIN | `$3,000.00` | `$0.00` | `0.00 %` | `$0.00` | `$0.00` |
| **Grand** | | **`$6,200.00`** | **`$160.00`** | **`2.58 %`** | **`$30.00`** | **`$130.00`** |

`VGS.AX` is listed on nil payments because it was bought before the cut-off, and its own later sale
and later payment are both excluded by it. A holding bought *after* the cut-off produces no row at
all, and its payments drop out with it.

The payment view carries the same two figures for the one ticker on screen. `Total Investment` runs
the identical sums narrowed to that ticker, and `Yield` is `Total Amount / Total Investment x 100`.

> Both are still filtered by the **Portfolio dropdown and Main Only**, not by any one row's code.
> So a ticker held in two portfolios reports different figures as that filter changes: seeded with
> `100.00` and `40.00` in a main portfolio and `25.00` in a non-main one, `Total Investment` reads
> `140.00` with Main Only ticked, `165.00` unticked, and `25.00` with the non-main portfolio
> selected on its own.

> Every total carries a `$`, because every figure feeding it is in AUD by the time it gets there.
> There used to be a rule about this — a total was left bare unless every row behind it shared one
> dollar currency, since adding AUD to USD produces an amount in neither. Converting first is what
> retired the rule: there is nothing left to be careful about.

A note line under the filters says how many rows are showing and which filters are narrowing them,
so an empty table is explainable rather than mysterious.

#### Every figure is in Australian Dollar, currency by currency

The same conversion [Portfolio summary](#every-figure-is-in-australian-dollar) makes, by the same
machinery and at the same one rate for the whole page, with the statement said above the table in
the same words. What is particular to this page is **where the converting has to happen**.

This page does its adding in SQL — `Sum(Selling_Total_Amount)`, `Sum(Total_Amount)`, and the
`Sum(IIf(Is_Reinvested ...))` pair that splits the payments — and a `Sum` does not care what
currency its rows are in. So **the three grouped reads now group by `[Currency]` as well**, and
each group is converted out of what it is actually in before the parts are added together:

| Read | Was grouped by | Now grouped by |
| --- | --- | --- |
| what selling has returned | `Portfolio_Code`, `Full_Ticker` | and `Currency` |
| what it has paid out | `Portfolio_Code`, `Full_Ticker` | and `Currency` |
| the payment view's own investment | nothing — one `Sum` over everything | `Currency` |

The purchases were already read row by row, so each lot converts out of its own currency without
any regrouping — which matters, because the lots of one holding do not have to share a currency.

**The yield is what this buys.** `Total / Investment x 100` divides two figures that have to be in
one currency to mean anything; before, a holding paid in USD against a cost in AUD produced a
number with no interpretation at all, and the page's only defence was to decline the dollar sign
on the totals. Now both sides are AUD and the division says what it looks like it says.

> **Rates are read before any of the tables are opened.** The conversion happens inside the read
> loops, and this connection will not have a second reader opened while the first is live — the
> same constraint that makes the portfolio summary read its aggregate out in full before looking
> up a price. So a refresh starts by loading every rate in `TblCurrCode` in one pass, and the
> conversion itself never touches the database. [Portfolio summary](#portfolio-summary) does the
> same, for the same reason.

A currency with no rate on record is named in the note and shown unconverted, exactly as on the
portfolio summary. Whether it is *said* waits until a figure actually needs it, so a currency set
up in Currency Setup but never used raises nothing.

#### Payments are taken at their recorded AUD

**What a holding has paid is not converted at today's rate any more.** Every payment is counted at
its **`Total_Amount_In_AUD`**, the AUD figure entered against it as **Total Amount (AUD)** on
[ETF/Stock Distribution/Dividend](#etfstock-distribution-and-dividend-rules), as it stands. That
is the amount that actually reached the account in Australian dollars, rather than a foreign amount
re-priced at whatever the rate is on the day the page is opened. The investment side is unchanged:
purchases and sales are still converted at today's rate, as described above. The currency line
says both: *payments as recorded in AUD, investment at Dec 2026 rates*.

| View | How the payments are read |
| --- | --- |
| **Full Ticker** `All` (one row per holding) | The grouped read sums `Total_Amount_In_AUD` straight into AUD, alongside the reinvested and not-reinvested split, still grouped by `Currency` (see the fallback below) |
| **one ticker** (every payment) | Each row's `Total_Amount_In_AUD`, shown and added up as it is |

**The fallback.** A row with nothing in `Total_Amount_In_AUD` is counted by converting its
`Total_Amount` out of its `Currency` at today's rate, exactly as every payment used to be, so it is
never read as nil. No row should need it: the column was filled from `Total_Amount` on every
existing row when it was added, and the page saves it with every payment. In the summary's grouped
read the two parts are summed side by side, with `IIf(IsNull(Total_Amount_In_AUD), ...)`, so the
AUD part needs no rate and only the fallback part is converted, a currency group at a time.

> When it was switched over, all 26 recorded payments were in AUD with `Total_Amount_In_AUD` equal to
> `Total_Amount`, so no total moved: $55.32 across the whole history, `VVLU.AX` $8.92. The
> difference shows once a payment in another currency is recorded with its own AUD amount. Then the
> page counts that AUD amount, where it used to re-convert the foreign one.

> **Back** was sharing a `TabIndex` with the first aggregate caption, so which of the two Tab
> reached first was down to z-order. It has one of its own now.

#### Generate Excel

Writes what is on screen to a `.xlsx` — the four filters, the note, the aggregate labels, then the
table. **Whichever of the two tables is showing is the one exported**, with its own headings: the
seven-column summary on `All`, the five-column payment list for a single ticker. The aggregate rows
follow the same view, so the sheet always matches the screen it was taken from.

The file is named:

```
ETF_Stocks_Dividend_History _ yyyyMMddHHmmss _ <Portfolio> _ <Yes|No for Main Only> _ <Full Ticker> _ <Financial Year> .xlsx
```

for example `ETF_Stocks_Dividend_History_20260905175507_All_No_All_All.xlsx`. Because the Portfolio dropdown shows
*descriptions*, a name like `Oz Betashares Direct` puts spaces in the filename — legal, and the same
as [Portfolio summary](#portfolio-summary) already does.

Every cell is written as text, for the reason given under Portfolio summary: left to itself Excel
re-reads the values and throws away the formatting on screen, so `-$76.05` comes back as a red
`($76.05)` and `4.10 %` turns into a fraction. Excel is driven with a single bulk write, every COM
object is released explicitly, and the Excel process is killed as a backstop so exports cannot pile
up invisible copies.

The button refuses an empty table rather than producing a sheet with nothing under the headings.

#### Generate to Google Drive

Beside it sits **Generate to Google Drive**, which builds the same workbook and uploads it as a
Google Sheet instead of saving it locally. It works exactly as it does on
[Portfolio summary](#portfolio-summary) — one Sheet reused by name, signed in from scratch each
click — and all of that is set out under [Generate to Google Drive](#generate-to-google-drive).
Two things are this page's own:

- **The Sheet is a different file.** It is called **Financial Balance ETFs or Stocks Dividend
  History**, from `DividendHistoryGoogleSheetName` in `app.config`. The two pages produce
  different shapes — a holding per row against a payment per row — so they do not share one.
- **The extra tabs are financial years, not holdings.** With **Full Ticker** *and* **Financial
  Year** both on `All`, the Sheet carries the whole history first and then one tab per financial
  year.

### Dividend history calendar

`Inquiry` ▸ ETF/Stock ▸ ETF/Stock Dividend History Calendar answers **what has the portfolio
actually been paid, month by month**, over the last twelve months or over one financial year. It is
the backward-looking twin of [Forecast dividend calendar](#forecast-dividend-calendar) and is laid
out the same way, so the two can be read side by side.

| Control | What it does |
| --- | --- |
| **Portfolio** and **Main Only** | Exactly what they do on [Forecast dividend calendar](#forecast-dividend-calendar): descriptions shown, codes filtered on, Main Only ticked when the page opens and narrowing the dropdown as well as the rows. `All` with Main Only ticked keeps main portfolios only, so a payment with no portfolio code drops out with the rest. |
| **Period** | Which months the calendar covers: **Last 12 months** (the default), or one of the financial years in `TblFinancialYear`, listed newest-closing first, the same order [Dividend history](#dividend-history) uses. Changing it redraws the page. |

#### The period

| Period | Columns | Pay dates counted | Investment measured at |
| --- | --- | --- | --- |
| **Last 12 months** | the month you are in and the eleven before it, oldest on the left | the 1st of the first month to the last day of the current month | today |
| **a financial year**, e.g. `2025-2026` | one per month from its `Start_Date` to its `End_Date`: twelve for a normal year, Jul to Jun | `Start_Date` to `End_Date` exactly | its `End_Date` if the year has closed, otherwise today |

On Last 12 months a distribution already recorded this month shows up, and this month appears on
both calendars: here as what has been recorded so far, and on the forecast as what is still due.

On a financial year that is still running, every month of the year is shown. Payments already
recorded with a later pay date count too (a December payment entered in November shows under
December). Months not yet reached are simply empty.

The columns are `Full Ticker`, one per month headed `MMM yyyy`, `Total` and `Yield`. A bold totals
row closes the grid, one figure per month. The number of month columns follows the period, so a
financial year set up longer or shorter than twelve months gets as many columns as it spans.

#### The Yield column

Each ticker's **Yield** is its `Total` ÷ its own investment × 100, so the period's yield on cost for
that ticker. Its investment is worked out the same way as
[Grand Total Investment](#under-the-grid), restricted to that ticker: purchases' `Real_Total_Cost_Base`
less sales' `Selling_Total_Amount` up to the period's investment date (see [The period](#the-period)),
for the same Portfolio / Main Only selection, each grouped by currency and converted to AUD.

- **A ticker with nothing left invested shows `-`.** That covers a ticker sold out since it paid, or
  one whose sales returned more than it cost. There is no denominator, and `0.00 %` would read as
  though it had paid nothing.
- **The totals row shows the overall yield**, the same figure as the **Yield** label under the grid.
  It is not an average of the rows, which would weigh a small holding the same as a large one.
  Grand Total Investment is the per-ticker investments added up, so the column and the label come
  from one set of figures. It also includes holdings that paid nothing in the window, which have no
  row, so the visible rows' investments can add up to less than the grand total.

#### What counts

Every row of `TblETFStocksDistributionDividend` whose `Pay_Date` falls inside the window, after the
two filters. Nothing is estimated. Each ticker paid anything in the window gets one row, **sold or
not**: a holding sold since still paid what it paid, and leaving it out would understate the year.
A ticker that paid nothing in the window does not appear. A month with no payment for a ticker is
left blank rather than showing `$0.00`.

#### Every figure is in Australian Dollar

Each payment is counted at its **`Total_Amount_In_AUD`**, the AUD amount recorded against it as
**Total Amount (AUD)** on [ETF/Stock Distribution/Dividend](#etfstock-distribution-and-dividend-rules),
as it stands. It is not converted again at today's rate. This is the same rule as
[Dividend history](#payments-are-taken-at-their-recorded-aud), including its fallback: a row with
nothing in that column is counted by converting `Total_Amount` out of its own `Currency` at the
current month's rate, so it is never read as nil.

Investment (purchases and sales) is still converted at the current month's rate, by the same
method as Dividend history: every rate is loaded before the data reader opens, and a currency with
nothing in `TblCurrRate` is shown unconverted and named in the note, not passed off as converted.
The note under the grid says which is which: *payments as recorded in AUD (Total Amount (AUD) on
ETF/Stock Distribution/Dividend), investment at Dec 2026 rates*.

#### Under the grid

| Label | Is |
| --- | --- |
| **Grand Total Investment** | money actually put in and not yet taken back out, as at the period's investment date (today, or the close of a financial year already over), across the same Portfolio / Main Only selection: `Real_Total_Cost_Base` from `TblETFStocksPurchase` less `Selling_Total_Amount` from `TblETFStocksSale`, each grouped by currency and converted to AUD. On Last 12 months this is the same figure [Dividend history](#dividend-history) calls Grand Total Investment; on a closed year it matches Dividend history with that year chosen. Reinvested units add no cost, and the figure can go negative when sales have returned more than was paid. It covers every holding in the selection, whether or not it paid anything in the window |
| **Grand Total Dividend (*period*)** | everything in the grid. The caption names the period: *(Last 12 Months)* or e.g. *(2025-2026)* |
| **Yield** | Grand Total Dividend ÷ Grand Total Investment × 100, so the period's payments as a yield on what was tied up at its end. It reads `0.00 %` when the investment is nil or negative, the same rule Dividend history applies |
| **Total Reinvested** | the part of it recorded with `Is_Reinvested` ticked |
| **Total Not Reinvested** | the rest |
| **Monthly Average** | the grand total divided by the **months elapsed**: the period's months up to and including the month you are in. That is twelve for Last 12 months and for a closed financial year. On a year still running it is only the months come round so far, so the figure reads as a rate so far: 2026-2027 in November is $53.39 ÷ 5 = $10.68, not ÷ 12. A payment already recorded for a later month is in the grand total, so it lifts the average early. A period wholly in the future has no months elapsed and reads $0.00 |

Below them, a note gives the exact date range and the period it belongs to, how many payments and
tickers it covers, the date the investment is measured at, how many of the period's months the
Monthly Average is over (*over the 5 of 12 month(s) elapsed*), and the rate month used for currency
conversion. The note beside the filters names the period too.

#### Exports

Each tab of an export is laid out the same way: heading, filters (Portfolio, Main Only and
**Period**), note, the six totals, then the grid with its totals row, every cell written as text.

**Generate Excel** writes what is on screen and nothing more: one tab, named after the period
chosen. The file name is

```
ETF_Stocks_Dividend_History_Calendar _ yyyyMMddHHmmss _ <Portfolio> _ <Yes|No for Main Only> _ <Period> .xlsx
```

for example `..._All_Yes_Last 12 months.xlsx` or `..._All_Yes_2025-2026.xlsx`.

**Generate to Google Drive writes every period into one Sheet, a tab each.** The Sheet is called
**Financial Balance ETFs or Stocks Dividend History Calendar**, from
`DividendHistoryCalendarGoogleSheetName` in `app.config`. It is the same Sheet the page has always
written to, so an existing link carries on working.

- **The tabs:** the period on screen first, then every other period in the dropdown's order: Last
  12 months, then each financial year, newest first. With 2026-2027 on screen that is **2026-2027 |
  Last 12 months | 2025-2026**. Each tab is named after its period, and the first is the one showing
  when the Sheet opens.
- **Every period on every run.** Drive replaces the whole file on each upload; it takes a file,
  not a tab. So the button cannot refresh one period and leave the rest, and writes all of them each
  time, the way [Yearly summary](#yearly-summary) sends every year. Every tab is as current as the
  last click.
- **Portfolio and Main Only apply to every tab.** Only the period varies between them.
- **Each tab is the page put into that period and read back**, not a second query, so a tab shows
  exactly what the screen would. The page is put back to the period it was on afterwards. This is
  the same method [Dividend history](#dividend-history) uses for its per-year tabs.
- **Nothing on screen is required.** A period with no payments is still a tab, headings and totals
  with no rows, and the others still carry their figures, so the Drive button does not refuse an
  empty screen the way the Excel button does.
- The success dialog lists the tabs that went in.

The rules under [Generate to Google Drive](#generate-to-google-drive) apply as for every page.

### Ticker historical data

`ETF_Stocks_Ticker_Historical_Data`, shown as **ETF/Stock Ticker Historical Data** under
`Inquiry` ▸ ETF/Stock, is everything on record for **one ticker**: every purchase, every sale and
every distribution or dividend, each in a table of its own with its totals underneath. It reads
`TblETFStocksPurchase`, `TblETFStocksSale` and `TblETFStocksDistributionDividend`,
`TblETFStocksPrice` for the [latest price](#latest-price), and `TblETFStocks`,
`TblETFStocksPortfolioCode` and `TblFinancialYear` for its dropdowns. It writes nothing.

| Control | Does |
| --- | --- |
| **Portfolio** and **Main Only** | Exactly what they do on [Dividend history](#dividend-history): descriptions shown, codes filtered on, Main Only ticked when the page opens and narrowing the dropdown as well as the rows. `All` with Main Only ticked keeps main portfolios only, so a row with no portfolio code drops out with the rest. |
| **Full Ticker** | Every `TblETFStocks.Full_Ticker`, alphabetically, **with no `All`**. The page is one ticker's history, so one is always chosen; it opens on the first. |
| **Financial Year** | `All`, then `TblFinancialYear.Name` newest-closing first. A year is a **window**: only rows dated inside it, both ends included, by `Trans_Date` for purchases and sales and `Pay_Date` for payments. That differs from Dividend history's summary table, where a year is a cut-off. |

Every change to a control redraws all three tables. Each is **newest first**, and rows on the
same day are in reverse `Portfolio_Code` order. Sorting by clicking a heading is switched off:
the order is part of what the page says, and a click would sort the formatted text, putting
`$9.00` after `$10.00`.

> **Purchase runs the full width, with Sale and Distribution/Dividend side by side beneath it.**
> Three tables stacked would not fit: the screen's working area is 752px high, and the page
> already comes up at about 703 — designed 1264×680, grown by the `AutoScaleMode.Font` quirk
> described under [A note on page sizes](#a-note-on-page-sizes). Purchase gets the width because
> it has thirteen columns, against eight and four.

#### Purchase

From `TblETFStocksPurchase`, one row per lot:

| Column | From | Shown as |
| --- | --- | --- |
| `Purchase Date` | `Trans_Date` | `dd-MMM-yyyy` |
| `Portfolio Code` | `Portfolio_Code` | |
| `Unit` | `Unit` | four places, as on every page that lists units |
| `Original Cost Base` | `Original_Cost_Base` | `$`, two places |
| `Cost Base` | `Cost_Base` | `$`, two places |
| `Fee` | `Fee` | `$`, two places |
| `Original Total Cost Base` | `Original_Total_Cost_Base` | `$`, two places |
| `Total Cost Base` | `Total_Cost_Base` | `$`, two places |
| `Real Total Cost Base` | `Real_Total_Cost_Base` | `$`, two places |
| `Is Sold` | `Is_Sold` | `Y` / `N` |
| `Sold Date` | `Sold_Date` | `dd-MMM-yyyy`, blank on a lot not sold |
| `Sale Id` | `Sale_Id` | blank on a lot not sold — see [The Sale Id](#the-sale-id) |
| `Is Free` | `Is_Free` | `Y` / `N` |

Underneath, in three columns:

| Total | Worked out as |
| --- | --- |
| **Total Purchase Unit** | `Unit`, summed |
| **Total Current Unit** | `Unit` where `Is_Sold` is false |
| **Total Sold Unit** | `Unit` where `Is_Sold` is true |
| **Average Cost Base** | sum of `Total_Cost_Base` ÷ Total Purchase Unit |
| **Average Real Cost Base** | sum of `Real_Total_Cost_Base` ÷ Total Purchase Unit |
| **Latest Price (*dd-MMM-yyyy*)** | the newest `TblETFStocksPrice.Price` for the ticker, with its date in the caption — see [Latest price](#latest-price) |
| **Grand Total Cost Base** | `Total_Cost_Base`, summed |
| **Grand Total Real Cost Base** | `Real_Total_Cost_Base`, summed |

**Every total is taken from the rows in the table**, as they are read, so what is underneath and
what is above can never disagree — narrow the portfolio or the year and the totals narrow with it.
Current and Sold always add up to Purchase.

**Both averages divide by every unit bought, sold or not**, so they describe what the ticker cost
on the way in rather than what is still held. A reinvested or free lot has a
`Real_Total_Cost_Base` of `0`, which is why Average Real Cost Base sits below Average Cost Base
for a ticker that has had either. With no units at all there is nothing to divide by, and both
averages read `$0.00`.

##### Latest price

Under the two averages, so what a unit cost can be read straight against what one is worth
now, is the ticker's **newest price on record**:

```
select top 1 Price_Date, [Price], [Currency] from TblETFStocksPrice
 where Full_Ticker = ? order by Price_Date Desc
```

- **It is the only figure in the Purchase section that ignores the Portfolio and Financial Year
  filters.** A price belongs to the ticker, not to a portfolio, and "latest" means the newest
  there is, whatever year is chosen — the same lookup
  [Portfolio summary](#portfolio-summary) makes. Choosing 2025-2026 narrows the lots and the
  averages to that year but leaves the price where it is.
- **Its date goes in the caption** — `Latest Price (06-Oct-2026)` — because nothing on the
  page refreshes prices. They are recorded on [ETF/Stock Price](#etfstock-price-rules), and
  one taken weeks ago reads very differently from one taken today.
- **A price carries a currency of its own**, normally the ticker's. When it is not the one
  shown at the top of the page, it is named in front of the figure — `USD $12.34` — so it
  cannot be read as being in the same money as the averages beside it.
- A ticker that has never been priced shows `Latest Price` and `-`.

#### Sale

From `TblETFStocksSale`, one row per sale:

| Column | From | Shown as |
| --- | --- | --- |
| `Sold Date` | `Trans_Date` | `dd-MMM-yyyy` |
| `Portfolio Code` | `Portfolio_Code` | |
| `Sale Id` | `Sale_Id` | the same id the lots it closed carry in the Purchase table |
| `Unit` | `Unit` | four places |
| `Sold Price Per Unit` | `Selling_Price_Per_Unit` | `$`, two places |
| `Sold Total Amount` | `Selling_Total_Amount` | `$`, two places |
| `Profit/Loss On Paper` | `Profit_Or_Loss_On_Paper` | `$`, two places, **green above zero, red below** |
| `Real Profit/Loss` | `Real_Profit_Or_Loss` | `$`, two places, **green above zero, red below** |

Underneath: **Total Sold Unit** (`Unit`, summed), **Grand Total Sold Amount**
(`Selling_Total_Amount`, summed), **Total Profit/Loss On Paper** and **Total Real Profit/Loss**,
the last two coloured the same way. Zero is left black, in the cells and in the totals: it is
neither a gain nor a loss. A loss reads `-$2.50`, not `$-2.50`.

> The Sale table's **Total Sold Unit** and the Purchase table's are not the same figure and need
> not agree. One counts units on sale rows, the other units on lots flagged sold, and a year
> filter can put a lot bought in one year and the sale that closed it in another.

#### Distribution/Dividend

From `TblETFStocksDistributionDividend`, one row per payment: `Pay Date` (`Pay_Date`,
`dd-MMM-yyyy`), `Portfolio Code`, `Amount` (`Total_Amount`, `$`, two places) and `Is Reinvested`
(`Is_Reinvested`, `Y` / `N`). Underneath, **Total Distribution/Dividend** is `Total_Amount`
summed, reinvested or not.

#### Currency

**Nothing on this page is converted.** Every amount is shown in the currency it was recorded
in, and the **Currency** at the top right says which. That is the opposite choice to
[Dividend history](#every-figure-is-in-australian-dollar-currency-by-currency), and deliberate:
one ticker trades in one currency, so its history reads best in that currency, and converting
it would mix exchange-rate movements into what the ticker itself did.

The currency shown is the **first one found for the ticker**: its newest purchase, or failing
any purchase its newest sale, or failing that its newest payment. It is looked up for the
ticker alone, **ignoring the Portfolio and Financial Year filters**, so a year in which nothing
happened still says what the ticker trades in. A ticker that has never been bought, sold or
paid shows `-`. Every amount takes a `$` whatever the currency; the label is what says which
dollar.

**If the rows on screen are in more than one currency, the note line says so**, naming them,
and so it does if their one currency is not the one at the top. Their totals are still the
rows added up as they stand, so a USD payment among AUD ones is counted as though it were AUD.
No ticker in the live data has rows in two currencies today; the warning is there for a row
entered against the wrong one.

The note line itself counts what is on screen and names what is narrowing it, for example:

```
7 purchase(s), 2 sale(s), 4 distribution/dividend(s)   -   main portfolios only, financial year 2025-2026  (01-Jul-2025 to 30-Jun-2026)
```

A financial year with no dates set up is named in the note as applying no filter, rather than
silently showing everything.

### Price chart

`ETF_Stocks_Price_Chart`, shown as **ETF/Stock Price Chart** under `Inquiry` ▸ ETF/Stock, plots
what `TblETFStocksPrice` holds for a single ticker. It reads and never writes.

Two filters drive it, and changing either redraws immediately:

| Filter | Comes from | Default |
| --- | --- | --- |
| Full Ticker | `TblETFStocks.Full_Ticker`, alphabetical | the first ticker |
| Financial Year | `All`, then `TblFinancialYear.Name` newest closing year first | `All` |

`All` charts every price on record for the ticker. Naming a year restricts the prices to
`Price_Date` between that year's `Start_Date` and `End_Date` inclusive — so the earliest and
latest points become the first and last prices *within the year*, not overall.

#### Choosing which prices to plot

At most **eight** points are drawn, which is as many as the axis can label before the dates run
together. When the ticker has eight prices or fewer in range, all of them are plotted. Above
that, the points are chosen by walking evenly across the ordered list:

```
index = round( i × (count - 1) / 7 )   for i = 0 .. 7
```

Because `i / 7` runs exactly 0 to 1, the first and last prices are always kept — they are the
ends of the range being shown — and the six in between land at even intervals. Twenty prices,
for instance, plot as positions 0, 3, 5, 8, 11, 14, 16, 19.

Spreading them this way rather than taking any eight matters for real data: a ticker priced
daily for one week and then not again for a year would otherwise chart as a single flat week.

> **The points are chosen evenly, not at random.** The request asked for "random price in
> between ... with as big as spread as possible". Even spacing is what produces the largest
> possible spread, and it also means the same ticker draws the same chart every time it is
> opened — a genuinely random pick would move the line about on each viewing and make two
> readings of the same data disagree. If randomness is actually wanted, `Spread` in
> `ETF_Stocks_Price_Chart.cs` is the single method to change.

#### What is displayed

- The **currency label** shows the `Currency` of the *first* price in range — the earliest one —
  and the Y axis title repeats it. A ticker whose prices are not all in one currency is not
  detected here; see [Multi-currency handling](#multi-currency-handling).
- The **X axis** carries the full date, formatted `dd-MMM-yyyy` in `en-AU` — the same format the
  rest of the app uses for a date. Labels are the plotted dates themselves, so every point is
  distinct even when several prices fall in one month. The axis is a series of points in date
  order, not a calendar: the gap between two labels is one price to the next, not elapsed time,
  so an eight-point line spanning two years and one spanning a week look alike. The note line
  under the filters gives the real range.
- The **Y axis** is the price, with each point labelled `#,##0.00` and carrying a tooltip of its
  date and amount. It is **not anchored at zero** (`IsStartedFromZero = false`): a share
  moving $24 to $38 is the whole point of the chart, and a zero baseline squeezes that into
  the top third. This is the usual way a price series is drawn, but it does mean the
  vertical scale exaggerates movement compared with a zero-based chart — read the axis, not
  the slope.
- A **note line** under the filters reports how many of how many prices were plotted and the
  range they span, e.g. `8 of 20 price(s) plotted, 15-Jan-2025 to 15-Aug-2026 - spread evenly across
  the range`.
- A ticker with no price in range draws nothing and says so in the note rather than showing an
  empty grid.

---

### Portfolio summary

`ETF_Stocks_Portfolio_Summary` aggregates `TblETFStocksPurchase` into one row per `Full_Ticker`.
It only ever counts **unsold** lots (`Is_Sold = False`) — a sold lot leaves the portfolio. Every
amount on it is shown in **Australian Dollar**, whatever currency the lot was bought in — see
[Every figure is in Australian Dollar](#every-figure-is-in-australian-dollar).

The **Portfolio** dropdown offers `All` plus one entry per row in `TblETFStocksPortfolioCode`,
showing the `Description`. Picking one filters on that row's `Portfolio_Code`; `All` applies no
code filter. The dropdown holds descriptions but the codes are kept in an index-aligned list, so
two portfolio codes sharing a description still filter correctly.

A **Main Only** checkbox narrows everything to portfolio codes marked `Is_Main`, and is **ticked when the
page opens**, so the default view is main portfolios only. It filters the Portfolio dropdown as
well as the data, so a non-main portfolio cannot be selected while it is ticked —
otherwise the page would show an empty table with no explanation. A purchase carrying **no
portfolio code at all** is excluded too, since it belongs to no main portfolio. The note line says when the
filter is on.

A second **Full Ticker** dropdown chooses between two views. It is filled from the tickers the
selected portfolio actually holds — taken from the summary result rather than a separate query,
so the two views cannot disagree — and resets to `All` whenever the portfolio changes.

| Full Ticker | View |
| --- | --- |
| `All` | The per-ticker summary below, with its four totals. |
| a ticker | That ticker's individual unsold purchases, with its own eight totals. Summary and its totals are hidden. |

| Column | Derivation |
| --- | --- |
| `Full Ticker` | Grouping key. |
| `Total Unit` | `SUM(Unit)` |
| `Total Investment` | `SUM(Real_Total_Cost_Base)` — so DRIP lots add units but no cost. |
| `Avg Cost Base per Unit` | `Total Investment / Total Unit`, the two columns either side of it, when Total Unit is above zero, otherwise `0` — see below. |
| `Current Price` | Latest `TblETFStocksPrice` row for the ticker, by `Price_Date`. |
| `Price Differences` | `Current Price - Avg Cost Base per Unit`. **Green** above zero, **red** below. |
| `Total Current Amount` | `round(Total Unit x Current Price, 2)` |
| `Current Real Profit/Loss` | `Total Current Amount - Total Investment`. **Green** above zero, **red** below. |
| `Percentage Current Real Profit/Loss` | `Profit / Total Investment x 100` when investment is above zero, otherwise `0`. Same colouring. |
| `Percentage from whole portfolio` | `Total Current Amount / Total Portfolio Current Amount x 100` when that total is above zero, otherwise `0`. Not coloured. |

**`Avg Cost Base per Unit` is `Total Investment / Total Unit`**, so the row reads straight across:
what was really paid for the holding, spread over every unit held. It is worked from the
**AUD** Total Investment shown beside it, so it needs no conversion of its own, and multiplying it
back by Total Unit gives Total Investment again (to the rounding of the display).

It is a weighted average by construction, since a lot of a hundred units carries a hundred
times the cost of a lot of one. **What changed is how reinvested units count.** Total Investment
is `SUM(Real_Total_Cost_Base)`, which is `0` on a DRIP lot, so units that arrived by reinvesting
a distribution now **lower** the average: they add units but no cost. The column used to be
`SUM(Unit x Cost_Base) / SUM(Unit)`, where a DRIP lot counted at its notional `Cost_Base`, which is
a figure that did not match the Total Investment next to it. On the live portfolio the two now
agree on every row, e.g. `VHY.AX` $324.85 over 4.8930 units = **$66.39**.

> **`Price Differences` moves with it**, since it is `Current Price - Avg Cost Base per Unit`. A
> holding with reinvested units now shows a larger gain per unit (`VHY.AX` +$17.03), which is the
> gain on what was actually paid. The profit columns to the right were already worked from Total
> Investment and are unchanged.
>
> The **single-ticker view's** *Avg Cost Base per Unit* under its own grid follows the same rule, real
> cost base over units, so both views show the same figure for every holding — see
> [Single-ticker view](#single-ticker-view).

It sits **beside `Current Price` on purpose**, with `Price Differences` completing the trio:
what a unit cost, what it is worth now, and the gap between them. The columns to the right
are that same comparison multiplied out across the holding — which is why the trio comes
first. The single-ticker view puts the same three headings under its own grid, in the
same order.

`Avg Cost Base per Unit` is also **the one price-shaped column that does not need a price**,
so an unpriced holding still shows it. `Price Differences` does need one, and reads `-`
without it.

> **A ticker with no price row shows `-`** in the six price-derived columns rather than
> computing against a price of zero, which would misreport the holding as a total loss. It is
> left out of the portfolio total as well, so the remaining shares still add up to 100 %.

> A ninth column was absorbed by rebalancing, taking room from
> `Percentage Current Real Profit/Loss` and `Percentage from whole portfolio`, whose headings
> wrap and whose values never exceed `12.34 %`. **A tenth is what took the page past 900px**,
> to 1060. A heading wraps at spaces but never within a word, so the widest single word sets
> a column's floor — `Differences` wants 89px and `Profit/Loss` 84 — and ten columns of those
> plus their values do not fit 900. The two grids, the note, both sets of aggregates and the
> button row moved with it; the buttons, which had sat left of centre, are now centred.

`Percentage from whole portfolio` divides by a figure that is only known once every row has been
priced, so the grid is built in **two passes** — the first works out each row and the running
totals, the second renders. Prices are still fetched once per ticker.

Four totals sit below the grid, each the sum of its own column:

| Total | Derivation |
| --- | --- |
| `Total Portfolio Investment` | Sum of `Total Investment` across every row. |
| `Total Portfolio Current Amount` | Sum of `Total Current Amount`. |
| `Total Portfolio Current Real Profit/Loss` | Sum of `Current Real Profit/Loss`. **Green** above zero, **red** below. |
| `Percentage Portfolio Current Real Profit/Loss` | `Profit / Investment x 100` when investment is above zero, otherwise `0`. Same colouring. |

> An **unpriced holding has a known investment but no current value**, so it lifts the investment
> total while contributing nothing to the other two. The three money figures then stop
> reconciling, and the note line says how many holdings were left out. With every holding priced,
> `Current - Investment == Profit` holds exactly.

#### Single-ticker view

Picking a ticker lists every unsold purchase behind it, under the same portfolio filter:

| Column | Source |
| --- | --- |
| `Date` | `Trans_Date`, shown `dd-MMM-yyyy`. |
| `Unit` | `Unit` |
| `Cost Base Per Unit` | `Cost_Base` |
| `Fee` | `Fee` |
| `Total Cost Base` | `Total_Cost_Base` |
| `Real Total Cost Base` | `Real_Total_Cost_Base` |
| `Real Current Profit/Loss` | `Unit x latest price - Real_Total_Cost_Base`. **Green** above zero, **red** below. |
| `Portfolio Code` | `Portfolio_Code` |

Its eight totals, in order:

| Total | Derivation |
| --- | --- |
| `Total Unit` | `SUM(Unit)` across the lots listed |
| `Avg Cost Base per Unit` | `Grand Total Real Cost Base / Total Unit`, the same rule as the `All` view's column — see below |
| `Current Price` | Latest `TblETFStocksPrice` row for the ticker, by `Price_Date` |
| `Price Differences` | `Current Price - Avg Cost Base per Unit`. **Green** above zero, **red** below |
| `Grand Total Cost Base` | `SUM(Total_Cost_Base)` |
| `Grand Total Real Cost Base` | `SUM(Real_Total_Cost_Base)` |
| `Total Real Current Profit/Loss` | `SUM` of the profit column. Same colouring |
| `Percentage Total Real Current Profit/Loss` | the profit over the **real** cost base when that is above zero, otherwise `0`. Same colouring |

**The first four read as one story** — how many units, what a unit cost, what a unit is worth,
and the gap between the last two — before the cost-base and profit totals restate it in money
across the whole holding. That is why the per-unit trio sits directly under `Total Unit`
rather than after the cost bases: each line answers the one above it.

`Price Differences` is **per unit, not for the holding**. `Total Real Current Profit/Loss`
already says what the position is worth in total. Both now measure against the real cost base,
which a DRIP lot adds nothing to, so they agree in sign: `Price Differences × Total Unit` is the
holding's profit, to the rounding of the per-lot figures.

**`Avg Cost Base per Unit` is the real cost base over the units**, `Grand Total Real Cost Base /
Total Unit`, which is the same rule as the `All` view's column (`Total Investment / Total Unit`,
where Total Investment is the same `Real_Total_Cost_Base` summed). The two views therefore show
the same figure for every holding, and the same `Price Differences`. Reinvested lots carry no
real cost, so DRIP units **lower** the average. It used to be `SUM(Unit x Cost Base Per Unit) /
Total Unit`, which counted a DRIP lot at its notional cost base.

> **To the cent, it follows the `All` view rather than the label above it.** Each lot row, and
> so `Grand Total Real Cost Base`, is converted to AUD and rounded to the cent lot by lot. The
> `All` view converts the summed figure once. For a holding in another currency the two can end a
> cent apart: `SCHD`'s lots add to **$726.94**, while the `All` view's Total Investment is
> **$726.93**. The average is worked from the unrounded conversion, rounded once, exactly as the
> `All` view arrives at its figure. So both views show **$52.26** for SCHD, even though $726.94 /
> 13.9086 would round to $52.27. Checked across all 13 holdings in the live portfolio: both views
> agree on the average and on `Price Differences` for every one.

`Current Price` is the price already fetched for the profit column, not a second lookup.

A DRIP purchase is where the two cost-base totals separate: it has a `Total_Cost_Base` but a
`Real_Total_Cost_Base` of `0`, so its whole current value counts as profit, and the percentage
divides by the smaller real figure. If the ticker has no price at all, the profit column and
both profit totals read `-`, and so do `Current Price` and `Price Differences` — there is
nothing to take the average from — while the unit and cost-base totals, `Avg Cost Base per
Unit` among them, still compute.

#### Generate Excel

Writes what is on screen to a `.xlsx` — the filters, the aggregates, then the table, with the
single-ticker view exporting its own columns rather than the summary's. The file is named:

```
ETF_Stocks_Portfolio_Summary _ yyyyMMddHHmmss _ <Portfolio> _ <Full Ticker> .xlsx
```

for example `ETF_Stocks_Portfolio_Summary_20260905182154_All_All.xlsx`.

**Every cell is written as text**, and this is deliberate. Left to itself Excel re-reads every
value and throws away the formatting on screen: units lose their four decimals, `-$76.05` comes
back as a red `($76.05)`, `4.10 %` turns into a fraction, and what counts as a number at all
depends on the machine's locale. The export is meant to be what the reader is looking at, so the
cells are kept exactly as displayed. The trade-off is that the figures arrive as text, so a
spreadsheet formula over them needs converting first.

Excel is driven with one bulk write rather than cell by cell, every COM object is released
explicitly, and the Excel process is killed as a backstop — `Quit` does not always end it, and
without that an export could leave an invisible copy running.

#### Every figure is in Australian Dollar

`Total_Cost_Base` and friends are stored as bare numbers in whatever currency the lot was bought
in, with the currency itself on the purchase. **This page converts every one of them to AUD**,
and says so above the table:

> All amounts are in Australian Dollar (AUD), at Sep 2026 rates

`TblCurrRate.Curr_Rate` holds IDR per one unit, so the conversion goes through the rupiah the
way [the rest of the application](#multi-currency-handling) does:

```
AUD = amount x rate(currency) / rate(AUD)
```

**One month's rate is used for every figure on the page — this month's — rather than the rate of
the day each lot was bought.** That is what keeps the page's own arithmetic true: investment
plus profit still equals the current amount, the per-unit figures still reconcile with the
totals, and `Percentage from whole portfolio` still adds to a hundred. The cost of it is that a
holding bought when the dollar stood somewhere else shows no gain or loss from the currency
having moved since — **the profit on this page is what the price did, not what the exchange rate
did.**

> **The price is converted out of its own currency, not the purchase's.** `TblETFStocksPrice`
> carries a currency per row, filled in from whatever Yahoo quotes, and it does not have to
> match the one the holding was bought in — the live database has `GOOGL` priced in USD. The
> page used to format the price with the *purchase's* currency and multiply it straight into the
> current amount, so a ticker bought in AUD and priced in USD would have produced a current
> value that was in neither. Converting a figure means knowing what it is in, which is what
> forced the two apart.

Everything else follows. **Every amount now takes a `$`**, because every amount is in the same
currency: there is no longer a bare-unless-it-is-a-dollar-currency case, and no need to check
whether a total's rows all share a currency before labelling it. A negative still reads
`-$75.30`, not `$-75.30`, and unit counts and percentages still never take a sign.

Every rate a refresh could want is **read before a single row of data is**, in one pass over
`TblCurrCode`, and the conversion itself never touches the database afterwards. Partly that is
cost — `Mdl1.GetCurrRate` runs up to three queries a call, and looking one up per figure per
row would be thousands of them. Mostly it is that the converting happens *inside* the read
loops, and this connection will not have a second reader opened while the first is still live
— the same constraint that makes the aggregate below be read out in full before any price is
looked up.

> **A currency with no rate at all is said, not silently left alone.** `GetCurrRate` answers `1`
> for a currency it has never heard of, which would leave the figure unconverted while looking
> exactly like one that needed no converting. The page asks `TblCurrRate` directly whether it
> holds anything for that currency, and names any it could not convert in the note: *no currency
> rate on record for BHT, shown unconverted*.
> 
> A **stale** rate is a different matter and cannot be told apart from a current one:
> `GetCurrRate` falls back to the nearest rate it can find, so a 2013 rate answers a 2026
> question without complaint. Keeping them current is what
> [Get All Latest Currency](#get-all-latest-currency) is for.

The summary reads each ticker's currency with `Max([Currency])` rather than grouping by it,
which would otherwise split one ticker across several rows.

The aggregate is read fully before any price lookup, so no second reader is opened on the shared
connection while the first is still live.

> Three things already on the page were fixed on the way. **Going back to `All`
> from a single ticker was leaving the note stale** — `Show_View` made the summary grid visible
> again without rebuilding it, so the note still read *Unsold purchases of X* over a table of
> the whole portfolio. That was cosmetic while the note only described the filters; it stopped
> being cosmetic when the note started carrying which currencies could not be converted. And
> **the note had only one line of 549px** where its longest message wants 546 and a filtered
> view with unpriced holdings wants more; it has three now, and the two grids moved down twenty
> pixels to pay for them. **Generate Excel** and **Generate to Google Drive** also shared a
> `TabIndex`, so which of them Tab reached first was down to z-order.

The sample database ships with six currencies — AUD, BHT, IDR, SGD, USD, YEN — 8 accounts,
11 tickers with their latest prices, and a single portfolio code `B` ("Main Betashares Direct")
which is the default the transaction page selects.

---

### Yearly summary

`Yearly_Summary` is one calendar year on one page: **Income** and **Expense** side by side,
then **Asset** and **Liability** full width, each table with its own totals underneath and a
**Grand Total Differences (AUD)** at the foot. A **Year** dropdown carries `All` and the last ten
years. The December exchange rates for the chosen year sit bottom left — for `All`, the current
year's.

#### Generate Excel

The button sits **beside the Year dropdown** rather than down with **Back**, because it is the
one control on the page the dropdown does not govern: it exports **every year at once**,
whatever is on screen.

| Tab | Holds |
| --- | --- |
| `All` | the `All` view — always first |
| `2026`, `2025`, … | one per year on the dropdown, **newest first** |

The order is sorted rather than taken from the dropdown's own. `Mdl1.Fill_Year` happens to add
them newest-first already, but the workbook was asked for in that order, and a later change to
how the list is filled should not quietly reorder the tabs.

Each tab is the page **put into that year and read back**, not a second set of queries written
for the purpose — `Get_Data` is nine hundred lines of totalling, and a second copy of it would
drift. The Year dropdown is moved directly, with the page's own handler held off by a `Filling`
flag so each year is fetched once rather than twice; that this page's `Get_Data` is the most
expensive in the application is why the flag is there at all. The dropdown and both tables are
put back as they were found before the workbook is written.

> Assigning `Text` on a `DropDownList` does nothing at all when the value is not among its items,
> and it fails silently — which would leave a tab headed with one year sitting over another
> year's figures. The years come from the dropdown's own items so it cannot happen; it is checked
> anyway, because the cost of being wrong is a plausible-looking sheet of the wrong numbers.

**Within a tab the four tables are stacked, not laid out as the page is.** Income and Expense sit
side by side on screen; putting them side by side in a spreadsheet would mean offsetting one into
columns 7 onwards and leaving the two ten-column tables below straddling both. Each is written as
a section instead — heading, column headings, rows, then its totals — and every tab is ten
columns wide, the width of the Asset and Liability tables. The narrower Income and Expense tables
are padded out, so Excel is handed one rectangle.

Section headings, the column headings and every total line are bold; the column headings also
carry the grey fill the other exports use. Which rows those are is carried with the sheet rather
than recorded as three fixed row numbers — with four tables and ten separate totals there is no
single "the totals are here".

**Nothing is refused for being empty.** The other three export pages send one view and stop if it
has no rows. This one sends every year, and a year with nothing recorded in it is a fact about
that year rather than a reason to withhold the other ten.

#### Generate to Google Drive

Beside it sits **Generate to Google Drive**, which builds **the same tabs** — the one
`Build_Tabs`, so `All` first and the years newest-first either way — and uploads the workbook as
a Google Sheet instead of saving it locally. The mechanics are the ones set out under
[Generate to Google Drive](#generate-to-google-drive).

The Sheet is called **Financial Balance Yearly Summary**, from `YearlySummaryGoogleSheetName` in
`app.config`. **One file for the lot**, unlike
[Financial year historical](#financial-year-historical), whose setting is a prefix: every year is
already in this workbook a tab apiece, so there is nothing for the name to vary by.

**The title bar carries the progress**, where the other three pages use their note line — this
page has none. Building eleven tabs takes a moment and the sign-in then waits on a browser window
that opens behind this one, so a wait cursor on its own would leave nothing to read. It says
*building the workbook*, then *waiting for you to sign in to Google in your browser*, then
*uploading to Google Drive*, and is put back afterwards.

While either button is working, **both of them, Back and the Year dropdown are all disabled** —
the export moves the dropdown itself, so leaving it live would let a click land in the middle of
a tab being built.

---

### Yearly summary graph

`Yearly_Summary_Graph` draws the four totals the other two pages already work out, as four
lines over time. The **Year** dropdown is [Yearly summary](#yearly-summary)'s — `All` plus the
last ten years — and it is what decides the x axis:

| Year | x axis | Each point is |
| --- | --- | --- |
| `All` | the last ten years, oldest first | the figure [Yearly summary](#yearly-summary) shows for that year |
| a year | that year's twelve months, Jan to Dec | the figure **Monthly Inquiry** shows for that month |

Four checkboxes — **Asset**, **Liability**, **Income** and **Expense** — say which lines are
drawn, and all four start ticked. Unticking one takes its line off the chart, its entry out of
the legend and **its column out of the table underneath**, so the table always says exactly
what the chart says rather than carrying a blank column for something that is not drawn.
Untick all four and the title reads *Nothing selected* and the note asks for one.

#### It borrows the arithmetic rather than repeating it

None of these totals is a new calculation. Each is the one already on the page named above it,
read the same way:

| | A whole year | One month |
| --- | --- | --- |
| **Asset, Liability** | the balance at that year's last closed month — live `TblAsset` / `TblLiability` for the current year | that month's balance rows, or the live balance if the month was never closed |
| **Income, Expense** | every `TblMonthlyTrans` row posted in the year | every row posted in that month |
| **Converted at** | December of that year | that month |

Every account goes into IDR at its own currency's rate for the period — IDR is the base and is
never looked up — and the sum is divided into AUD once at the end. That is the conversion both
pages do, December's rate for a whole year included.

> **A month that was never closed shows the live balance**, because that is what Monthly
> Inquiry does: a month with no `TblMonthlyTrans` rows for a category, from `201002` onwards,
> falls back to `TblAsset` / `TblLiability`. Income and Expense have no running balance to
> fall back to, so they read nothing.
> 
> Drawn as a line this is visible in a way it never was one month at a time. Pick the current
> year and the Asset and Liability lines **run flat from the last closed month out to
> December**, repeating today's balance, while Income and Expense sit at zero beside them.
> That is the two pages agreeing rather than the graph inventing anything — the figures are
> read back against both pages and match to the cent — but it is worth knowing before reading
> a forecast into the flat part.

The four lines are blue, red, green and orange, in the order the checkboxes sit. The app's own
colours were no help: `0xFF8080` and `0xFF` are a verdict on a figure elsewhere — good or bad —
not a name for a category, so Asset and Income would have come out the same colour as each
other, and Liability and Expense the other one.

The page reads `TblMonthlyTrans`, `TblAcctRef`, `TblAsset`, `TblLiability` and `TblCurrRate`,
and writes nothing. It has no export: there is a table under the chart carrying every figure
on it, and nothing on the page that is not one of those two pages' own numbers.

---

### Excel exports

Six pages export: [Portfolio summary](#portfolio-summary),
[Dividend history](#dividend-history),
[Dividend history calendar](#dividend-history-calendar),
[Financial year historical](#financial-year-historical),
[Yearly summary](#yearly-summary) and
[Forecast dividend calendar](#forecast-dividend-calendar). They share these rules.

- **The form's name leads the file name**, so an export says which page produced it before
  anything else — `ETF_Stocks_Portfolio_Summary_...`, `ETF_Stocks_Dividend_History_...`,
  `ETF_Stocks_Dividend_History_Calendar_...`, `ETF_Stocks_FY_Historical_...`, `Yearly_Summary_...`,
  `ETF_Stocks_Forecast_Dividend_Calendar_...`. It is taken from the form's own `Name`
  property rather than typed out, so it cannot drift from the form it belongs to. The timestamp
  follows the prefix, then that page's own filters — except on
  [Yearly summary](#yearly-summary), whose name stops at the timestamp, since every year is in
  the one workbook and no filter narrows it.
- **Every cell is written as text**, for the reason set out under Portfolio summary.
- **An empty table is refused** rather than exported as headings with nothing under them — again
  except on [Yearly summary](#yearly-summary), which exports every year including the empty ones.
- The name is only what the Save dialog is *pre-filled* with; the reader can change it, and the
  dialog opens in Documents but remembers wherever it was last pointed.

All six also export [to Google Drive](#generate-to-google-drive), which builds the same
workbook and uploads it as a Google Sheet instead of saving it locally.

---

### Generate to Google Drive

[Portfolio summary](#portfolio-summary), [Dividend history](#dividend-history),
[Dividend history calendar](#dividend-history-calendar),
[Financial year historical](#financial-year-historical), [Yearly summary](#yearly-summary)
and [Forecast dividend calendar](#forecast-dividend-calendar) each have a button beside their
**Generate Excel**. It builds **the same workbook**, uploads it to the
signed-in user's Google Drive, and asks Drive to convert it into a Google Sheet on the way in.
The workbook itself is written to the temporary directory and deleted afterwards — it is only a
carrier. Nothing is saved locally; that is what the Excel button is for.

On each page both buttons go through one `Build_Sheet`, so the workbook and the Sheet are the
same sheet by construction rather than by two lots of layout code happening to agree.
`Write_Workbook` takes where to write it; only the caller differs. On the three pages that can
produce several tabs it takes a list of them, and on
[Financial year historical](#financial-year-historical),
[Dividend history calendar](#dividend-history-calendar) and
[Forecast dividend calendar](#forecast-dividend-calendar), which cannot, it takes the one sheet.

The six pages keep their own copies of that shape rather than sharing a base class — what they
lay out differs enough (different filters, different headings, one grid or four) that the common
part would be thinner than the plumbing to share it.

Everything below applies to both, except where a page is named.

#### One Sheet per name, reused

Unlike the Excel export, this does **not** make a new file each time. It writes to **the Sheet
of that name**, creating it the first time and replacing its contents after that — so the link
keeps working and anyone it has been shared with sees the current figures rather than collecting
a fresh file per export. The success dialog says whether it created or updated.

Everything below turns on **the name**, and how each page arrives at one is the only thing that
differs between them.

**One Sheet per page**, not one for the application. Each name comes from its own setting in
`app.config`:

| Page | Setting | Falls back to | Files |
| --- | --- | --- | --- |
| [Portfolio summary](#portfolio-summary) | `PortfolioGoogleSheetName` | *Financial Balance ETFs or Stocks Portfolio Investments* | one |
| [Dividend history](#dividend-history) | `DividendHistoryGoogleSheetName` | *Financial Balance ETFs or Stocks Dividend History* | one |
| [Dividend history calendar](#dividend-history-calendar) | `DividendHistoryCalendarGoogleSheetName` | *Financial Balance ETFs or Stocks Dividend History Calendar* | one, **a tab per period**: Last 12 months and every financial year |
| [Financial year historical](#financial-year-historical) | `FinancialHistoricalYearPrefixGoogleSheetName` | *Financial Balance ETFs or Stocks Financial Year Historical* | **a prefix** — one per financial year |
| [Yearly summary](#yearly-summary) | `YearlySummaryGoogleSheetName` | *Financial Balance Yearly Summary* | one |
| [Forecast dividend calendar](#forecast-dividend-calendar) | `ForecastDividendCalendarGoogleSheetName` | *Financial Balance ETFs or Stocks Forecast Dividend Calendar* | one |

The settings are named for the page rather than for Drive, which is what let the later pages take
names of their own instead of quietly sharing the first's. Sharing would have meant one page's
tabs overwriting another's on every export, since the three lay out different shapes — and
separate files can be shared with different people.

**The third is a prefix, not a whole name.** Financial year historical shows exactly one closed
year at a time, and a closed year is a record rather than a running figure, so the year on screen
is joined to the prefix and each year keeps a Sheet of its own. See
[that page](#financial-year-historical) for what that means in practice.

`Google_Drive` exposes them as `Portfolio_Sheet_Name()`, `Dividend_History_Sheet_Name()`,
`Dividend_History_Calendar_Sheet_Name()`, `FY_Historical_Sheet_Name(year)`, `Yearly_Summary_Sheet_Name()` and
`Forecast_Dividend_Calendar_Sheet_Name()` rather than taking the setting
key as an argument, so a call site cannot ask for a key that does not exist and silently get
somebody else's default. Only the prefixed one takes anything, which is the signature saying
which of them varies.

Neither name carries a timestamp, deliberately — a timestamp would make every run a different
file, which is the behaviour this replaces.

**Changing the name starts a new Sheet.** Both the search and the remembered id are keyed by
name, so after a rename the next run finds nothing under the new name and creates a file, leaving
the old Sheet in Drive untouched and no longer updated. To carry on with an existing Sheet,
either rename it in Drive to match or set that page's setting to what it is already
called.

Every run **looks first**, and writes to the file it finds. Replacing the contents is a `PATCH`
to the same file id rather than a delete and re-create, so the id, the link and any sharing all
survive.

It looks in two places, in order of how far they can be trusted:

1. **The id it wrote down last time**, if that file is still in Drive and still carries that name.
2. Failing that, **a search by name** for an untrashed Google Sheet.
3. Failing both, it creates one — and writes the new id down.

**Why the id is written down at all.** This button signs in from scratch on every click: no stored
token, a fresh consent every time. That does not sit well with `drive.file`, which grants access
*per file*. A brand-new authorisation is not a reliable way to inherit per-file access to
something an earlier one created, and when it does not carry over, the search finds nothing and a
second Sheet of the same name gets made. **That is the duplicate.** Writing the id down makes
"the same file every time" hold either way. A Drive file id is not a secret — it is in the URL of
the Sheet — so keeping it costs nothing that the design was trying to avoid by storing no token.

It is kept in `%APPDATA%\FinancialBalance\google_drive.txt`, one line per Sheet name, rather
than in the `.mdb`: the databases get copied between Sample, Current, Debug and Release, and a
file id has no business travelling with them. Delete the file and the next run falls back to
searching. A remembered id is **checked before it is used** — still present, still that name,
not in the bin — so a Sheet the user has deleted or renamed is never silently written over.

**A search that cannot be carried out is not the same as finding nothing.** If Drive refuses or
cannot be reached, the upload stops and says so rather than treating the unanswered question as
"nothing there" and making a second file — which is exactly how duplicates used to appear.

The `drive.file` scope is what makes searching by name safe: the query can only ever see files
**this application created**, so it cannot pick up something of the user's that happens to share
the name, and it cannot overwrite a file the app has no business touching.

**The same scope is the one remaining limit.** A Sheet of that name that this application did
not create — one made by hand, or under a different OAuth client — is invisible both to the
search and to the remembered id, so a file of its own is created rather than the existing one
being overwritten. From then on that new file is the one kept up to date. Overwriting a Sheet
the app did not create would mean asking for the full `drive` scope, which Google classes as
**restricted**: full verification and a security assessment, and read access to everything in the
Drive. That is a poor trade for a personal export, so it is deliberately not done.

If more than one Sheet already carries the name, the **most recently changed** one is written to
— the search asks for `orderBy=modifiedTime desc`, so which one gets overwritten is decided
rather than left to whatever order Drive answers in. The others are left alone; deleting a file
of the user's on a guess is not this button's business. The success dialog says how many were
found, since only one of them is being kept current and the rest will go stale.

#### The extra tabs

Whatever is on screen is always the **first tab**. What follows it depends on the page, and on
the filters being wide enough that per-tab detail says something the first tab does not:

| Page | Extra tabs when | One tab per |
| --- | --- | --- |
| [Portfolio summary](#portfolio-summary) | **Full Ticker** is `All` | holding |
| [Dividend history](#dividend-history) | **Full Ticker** *and* **Financial Year** are both `All` | financial year |
| [Financial year historical](#financial-year-historical) | never | — it is always one tab |
| [Dividend history calendar](#dividend-history-calendar) | **always** | period: the one on screen first, then Last 12 months and every financial year — see [that page](#exports) |
| [Yearly summary](#yearly-summary) | **always** | year, `All` first — see [that page](#yearly-summary) |

Narrow either dropdown and it is that one view, one tab. Financial year historical has no `All`
on its year dropdown at all — it is always showing one year, which is also why its Sheet is named
after that year rather than accumulating tabs.

[Yearly summary](#yearly-summary) is the other way about: its dropdown narrows the **screen** but
never the export, which is always every year. That is also why its Drive button, unlike the other
three, has nothing to check before it starts — there is no "current view" for it to find empty. On Dividend history **both** have to be
`All`: per-year tabs of a single ticker would not be the page the user is looking at, and
per-year tabs when one year is already chosen would be that same year twice.

The Excel button is unchanged on both pages — it exports what is on screen and nothing more,
since that file is a snapshot rather than something shared.

Each extra tab is produced by **putting the page into that view and reading it back**, not by a
second query written for the purpose — so a tab shows exactly what the user would see, and there
is no second copy of the logic to drift. The page is put back as it was found: the dropdown
returns to where it was and the table is redrawn, so the export leaves no trace on screen.

> **The `DropDownList` trap decides how each page drives itself.** Assigning a value that is not
> among a `DropDownList`'s items does nothing at all — silently — which would leave a tab headed
> with one thing sitting over another thing's rows.
>
> Portfolio summary sidesteps it: the ticker view is driven by setting which grid is visible and
> calling `Get_Detail` directly, never through `CmbTicker`. Dividend history cannot, because the
> year is a filter rather than a view — so it assigns `CmbFinYear.Text` from the dropdown's
> **own items**, where the value is present by construction, and then checks that it landed
> before building anything. The check is a tripwire, not an expected path: the cost of being
> wrong is a plausible-looking sheet of the wrong figures.
>
> `Build_Sheet` is told which ticker and which year the sheet is for rather than reading the
> dropdowns, for the same reason.

Tab names are the ticker or the year, put through Excel's rules: 31 characters at most,
`: \ / ? * [ ]` replaced, and made unique with a `(2)` suffix if two would collide — Excel
refuses a workbook with two tabs alike. `Full_Ticker` is 31 characters in the database, so it
only just fits.

The success dialog **names the tabs it wrote**, so it is obvious whether the extra ones went in
without having to open the Sheet to find out.

#### No new dependencies

This is written against the framework alone — `HttpWebRequest`, `TcpListener`,
`RNGCryptoServiceProvider`, and `JavaScriptSerializer` from `System.Web.Extensions`. The
alternative, Google's own `Google.Apis.*` packages, would have been less code but would have
brought a dozen or so DLLs to a program that **ships as one exe, one config and one mdb**. Two
framework references were added (`System.Web.Extensions`, `System.Configuration`); neither adds
anything to deploy.

#### Signing in

The sign-in happens in the user's **default browser**, not in a window of ours. That is not a
style choice: Google rejects OAuth requests made from embedded browser controls, so an in-app
dialog is not available however well it would match the rest of the application.

It is the OAuth 2.0 authorization code flow for installed applications, with PKCE:

1. a random `code_verifier`, and its SHA-256 as the `code_challenge`
2. a `TcpListener` on `127.0.0.1` on a port **the OS picks** — nothing to configure, and two
   copies of the program cannot collide
3. the browser is opened on Google's consent page
4. Google redirects back to that port with a one-time code, which is read straight off the socket
5. the code and the verifier are swapped for an access token

**Every click signs in again.** No refresh token is requested (`access_type=online`) and nothing
is written to disk, so there is no stored credential to leak and no session to go stale. The
request also carries `prompt=select_account consent`, which makes Google ask rather than wave
through an account it already knows. What it cannot do is force a password prompt — if the
browser is still signed in to Google the user picks an account instead, and that is the browser's
session, not something this program can clear.

`state` is generated per request and checked on the way back; a reply that does not match it is
refused. If nobody finishes in the browser within three minutes the listener gives up and says
so.

**Why `TcpListener` and not `HttpListener`:** `HttpListener` goes through HTTP.SYS, which wants
the URL prefix reserved with `netsh` or the process running as administrator. This application
has never needed either. A raw socket needs neither, and the redirect is a single GET that is
simple enough to read by hand. One detail found the hard way: the socket has to be **half-closed**
(`Shutdown(SocketShutdown.Send)`) before it is disposed, or the browser shows a connection reset
instead of the "you can close this tab" page.

#### The scope

`drive.file` — only the files this application creates. It cannot see anything else in the
Drive, which is the right level of access for something that only ever writes exports, and it
stays clear of the scopes Google treats as restricted.

#### The upload

One `multipart/related` POST to the Drive upload endpoint: the metadata, then the workbook.
Naming `application/vnd.google-apps.spreadsheet` as the target mime type is what makes Drive
**convert** the upload into a real spreadsheet rather than storing the xlsx as a file. The reply
is asked for `id,webViewLink`, and the link is offered in the success dialog with the option to
open it.

Google puts the reason for a refusal in the body of the failing response, which is far more use
than *"The remote server returned an error: (400) Bad Request"* — so the body is read and its
message shown instead.

#### Setting it up

The button does nothing until an OAuth client exists. It says so, and names what it needs, rather
than failing at the browser. What has to be created on the Google side — the Cloud project, the
Drive API, the consent screen, and a **Desktop app** client — is written up in
`GOOGLE_DRIVE_EXPORT_PLAN.md`. The resulting client id and secret go in `app.config`; see
[Configuration](#configuration).

---

## Posting rules

When a voucher is saved, `Mdl1.CreUpdActivaPassivaMonthlyTrans` applies a sign to the line amount
based on the account's type and whether the line is a debit or a credit, then routes it to the
right table:

| Account type | Debit (`D`) | Credit (`C`) | Accumulates into |
| --- | --- | --- | --- |
| `1` Asset | `+` amount | `−` amount | `TblAsset.Balance` |
| `2` Liability | `−` amount | `+` amount | `TblLiability.Balance` |
| `3` Income | `−` amount | `+` amount | `TblMonthlyTrans.Balance` |
| `4` Expense | `+` amount | `−` amount | `TblMonthlyTrans.Balance` |

Every line, regardless of type, is also appended verbatim to `TblDailyTrans` — that table is the
audit trail and the source `Daily_Input` reads back when you reopen a voucher.

Amending a voucher is implemented as delete-then-reinsert:
`Mdl1.DelActivaPassivaMonthlyTrans` reverses each stored line's effect on the balance tables before
the new lines are posted.

### Yearly statistic categories

`Yearly_Statistic` charts ten years for one account, or for a whole category. The **Category**
dropdown offers all four account types, and each is read the way its `Acct_Type` is maintained:

| Category | `Acct_Type` | Code prefix | Read as | Current year comes from |
| --- | --- | --- | --- | --- |
| Asset | `1` | `A` | closing balance | `TblAsset` (live) |
| Liability | `2` | `L` | closing balance | `TblLiability` (live) |
| Income | `3` | `I` | total for the year | `TblMonthlyTrans` |
| Expense | `4` | `E` | total for the year | `TblMonthlyTrans` |

Asset and Liability are **stocks** — a balance at a point in time — so past years take the balance
at that year's last closed month, and the current year reads the live balance table. Income and
Expense are **flows**, summed across every month of the year.

Picking a single account shows it in its own currency; picking `ALL <category> (as a whole)`
converts every account to AUD using December's rate for that year.

---

## Conventions

Several conventions are load-bearing — the code depends on them and will misbehave if they are
broken.

- **Account codes are five characters**, a one-letter type prefix plus a four-digit serial
  (`A0001`, `L0012`, `I0003`, `E0044`). Queries filter on the prefix directly, e.g.
  `where left(Acct_Code,1) = 'A'`, so **the prefix must agree with `Acct_Type`.**
- **Dates are text, not date types.** `Trans_Date` and `Curr_Date` are `yyyyMMdd`; `Trans_Month`
  is `yyyyMM`. This makes lexicographic string comparison equivalent to chronological ordering,
  which is what the `order by ... desc` and `<=` range queries rely on.
- **`Trans_Seq`** is a three-character sequence distinguishing multiple vouchers on the same date.
- **Combo boxes render as `"CODE - Name"`** and the code is recovered with `.Substring(0, 5)` for
  accounts or `.Substring(0, 1)` for types. Renaming the separator format would break every lookup.
- **`Current_Asset`** splits type-1 accounts into current and non-current for the balance sheet.
- **Every page answers Escape, via `Form.CancelButton = this.CmdBack`.** It is set in the
  designer, not by a key handler, and it is what makes Escape behave as a click on **Back**.
  A new page that omits it looks and works correctly until someone presses Escape and nothing
  happens. Every form except `Main_Form` — the launcher, which has no Back button — sets it.
  New pages should also carry the shared form background, `Color.FromArgb(255, 247, 238)`;
  the named `Color.OldLace` is a near-miss at `(253, 245, 230)` and shows as a subtly
  different shade beside the other pages.
- **`Main_Form` hides, every other form closes.** `Program.Main` runs `Application.Run(new
  Main_Form())`, so Main_Form *is* the message loop — a menu handler there must call `this.Hide()`.
  Every other form navigates with `this.Show()` on the target followed by `this.Close()` on itself.
  Calling `Close()` from a Main_Form handler quits the application instead of opening the page,
  with no error to explain it.
- **Every form sets `ControlBox = false`, and it follows from the rule above.** Because
  Main_Form only hides, closing a page any way *other* than through **Back** never brings it
  back: the page closes, Main_Form stays hidden, and the message loop keeps running with nothing
  on screen — the app appears to vanish while the process is still alive. Removing the title-bar
  buttons makes Back the only way out, which is why all thirty-three forms do it.
- **Buttons are Arial 8 on `SystemColors.Control`**, with `UseVisualStyleBackColor = false`.
  Left unset, a button inherits the form's cream background and renders visibly lighter and
  larger than every other button in the app.
- **No page is designed wider than 1264.** Windows clamps a window to the screen's working area
  on first show, and **anything past that clamp is clipped rather than scrolled** — there is no
  horizontal scrolling on these forms. The five widest pages were designed at 1340, which on a
  1280-wide screen came up with a 1284 client area: the **Back** button lost a third of itself and
  each wide grid lost 35px of its last column, silently, since nothing errors. 1264 leaves 20px of
  headroom under the clamp on such a screen rather than sitting on it. Heights are less
  constrained — several pages are taller than the working area and simply extend past the bottom.

---

## Multi-currency handling

Each account is denominated in one currency, and **balances are stored in that account's own
currency** — never pre-converted. Conversion happens at report time.

`TblCurrRate.Curr_Rate` holds **IDR per one unit** of the currency, so IDR is the pivot —
which is also what [Currency Rate Setup](#currency-rate-setup) asks Yahoo for:

```
amount_IDR   = Balance × GetCurrRate(Curr_Code, month)
amount_AUD   = amount_IDR ÷ GetCurrRate("AUD", month)
```

`Mdl1.GetCurrRate` resolves a rate for a given currency and month with a three-step fallback:

1. The latest rate **within** that month.
2. Failing that, the latest rate **on or before** the first of that month.
3. Failing that, the earliest rate **on or after** the month's end.

If none exists it returns `1`, silently leaving the amount unconverted — worth knowing when a
report shows an implausible figure for a currency with no rates loaded.

The `Rate` column on `TblDailyTrans` is a separate, per-line value captured at entry time and used
only for the debit-equals-credit check; it defaults to `1` and does not read from `TblCurrRate`.

---

## Project layout

```
C#.Net/
├── README.md
├── .gitignore                       # keeps Prod/ out of the repository
├── FinancialBalance/                # Visual Studio project
│   ├── FinancialBalance.sln
│   ├── FinancialBalance.csproj
│   ├── app.config
│   ├── Program.cs                   # entry point
│   ├── Google_Drive.cs               # OAuth and Drive upload, framework only
│   ├── Mdl1.cs                      # data access + shared helpers
│   ├── Main_Form.*                  # splash / menu
│   ├── Daily_Input.*                # voucher entry
│   ├── Monthly_Closing.*
│   ├── Monthly_Inquiry.*
│   ├── Yearly_Summary.*
│   ├── Yearly_Statistic.*
│   ├── Yearly_Summary_Graph.*       # the four totals as lines over time
│   ├── Setup_Acct_Type_Ref.*
│   ├── Setup_Acct_Ref.*
│   ├── Setup_Curr.*
│   ├── Setup_Curr_Rate.*            # rates, typed in or fetched
│   ├── Setup_Activa_Passiva.*
│   ├── Setup_Financial_Year.*
│   ├── Setup_Interval.*              # distribution/dividend intervals
│   ├── Setup_ETF_Stocks_Suffix.*
│   ├── Setup_ETF_Stocks.*
│   ├── Setup_ETF_Stocks_Flag.*       # portfolio codes
│   ├── Setup_ETF_Stocks_Div_Type.*
│   ├── Setup_ETF_Stocks_Div.*
│   ├── Setup_ETF_Stocks_Div_Alloc.*
│   ├── Setup_ETF_Stocks_Investment_Plan.*  # plans and their target allocations
│   ├── Setup_ETF_Stocks_Investment_Plan_By_Amount.*  # the same, from amounts typed in
│   ├── ETF_Stocks_Forecast_Dividend_Calendar.*  # twelve months of expected income
│   ├── ETF_Stocks_Forecast_Dividend_Allocation.*  # what a mix of amounts would pay
│   ├── ETF_Stocks_Investment_Plan.*   # a plan applied to an amount
│   ├── ETF_Stocks_Investment_Plan_Top_Holdings.*  # a plan looked through to its top companies
│   ├── Compound_Interest_Calculator.*  # savings growth, no database
│   ├── Dividend_Snowball_Calculator.*  # dividend income growth, no database
│   ├── Tax_Deductable_Interest_Calculator.*  # interest rate after tax, reads TblTaxAllocation
│   ├── Before_Tax_Interest_Calculator.*  # the same sum backwards, reads TblTaxAllocation
│   ├── Superannuation_Calculator.*     # super at retirement in today's dollars, no database
│   ├── Setup_State.*                 # the Australian states and territories
│   ├── Setup_Tax_Allocation.*        # tax rates and the share taxed at each
│   ├── Setup_Property_Rental_Expense_Type.*  # the kinds of rental expense
│   ├── Setup_Property.*              # properties, and whether they are sold
│   ├── Property_Purchase.*           # what each one cost to buy
│   ├── Property_Sale.*               # what each one fetched when sold
│   ├── Property_Rental_Income.*      # what it lets for, month by month
│   ├── Property_Rental_Bank_Expense.*  # what the borrowing on it cost
│   ├── Property_Rental_Expense.*       # rates, insurance and the rest
│   ├── Property_Summary.*            # one property end to end, read-only
│   ├── Setup_Super_Fund.*            # the list of super funds
│   ├── Setup_Super.*                 # super accounts
│   ├── Super_Financial_Year.*         # one year per super account
│   ├── Super_Balance_Historical.*     # latest year per account, read-only
│   ├── ETF_Stocks_Purchase.*         # buy entry
│   ├── ETF_Stocks_Sale.*             # sell entry, settles the lots
│   ├── ETF_Stocks_Price.*            # prices + Yahoo sync
│   ├── ETF_Stocks_Investment.*       # cash in / out of a portfolio
│   ├── ETF_Stocks_Distribution.*     # distributions and dividends
│   ├── ETF_Stocks_Cost_Base_Adjustment.*
│   ├── ETF_Stocks_FY_Reconciliation.*
│   ├── ETF_Stocks_Tax_Interest.*          # what the borrowing cost, by month
│   ├── ETF_Stocks_FY_Historical.*     # read-only view of the above
│   ├── ETF_Stocks_Portfolio_Summary.*
│   ├── ETF_Stocks_Portfolio_Diversification.*
│   ├── ETF_Stocks_Portfolio_Top_Holdings.*  # the portfolio looked through to its top companies
│   ├── Holdings_Lookup.cs           # looks tickers through to companies, shared by both top holdings pages
│   ├── ETF_Stocks_Dividend_History.*
│   ├── ETF_Stocks_Dividend_History_Calendar.*  # what was paid, month by month, last 12 months or a financial year
│   ├── ETF_Stocks_Ticker_Historical_Data.*  # one ticker's purchases, sales and payments
│   ├── ETF_Stocks_Price_Chart.*      # price line chart
│   ├── images/Project1.ico
│   └── bin/{Debug,Release}/         # build output + a copy of the .mdb
├── Sample Database/
│   └── Financial Balance.mdb         # reference data, no transactions
├── Prod/                             # git-ignored, see below
│   ├── Financial Balance.mdb         # the live data
│   ├── FinancialBalance.exe          # the copy actually run day to day
│   └── FinancialBalance.exe.config   # the live Google credentials
└── Publish/                          # ClickOnce output
```

`Prod/` is the copy of the application actually run, and is **ignored through `.gitignore`**.
It holds build output beside the real database and an `.exe.config` carrying live Google
credentials, none of which belongs in the repository — and since `bin/` is tracked here, an
unqualified `git add -A` would otherwise sweep those credentials in. Deploying to it means
copying `bin/Release/FinancialBalance.exe` over the one already there **and nothing else**: the
`.mdb` and the `.exe.config` beside it are live state rather than build output, and the copies
in `bin/` are a small sample database and a config with the credential keys left empty.

`Mdl1` is a static class holding the single shared `OleDbConnection` plus roughly two dozen
helpers: combo-box population (`Fill_Acct_Code`, `Fill_Curr`, `Fill_Month`, …), input validation
(`k_Numeric`, `k_Date`, `NumericKeyPress`), formatting (`FormatAmt`, `toLongDate`, `toLongMonth`),
and the two posting routines.

---

### A note on page sizes

The widest pages are **1264×620 to 1264×720**: ETF/Stock Financial Year Reconciliation, ETF/Stock
Cost Base Adjustment, ETF/Stock Financial Year Historical, Super, Super Balance & Historical
Data, and Property Summary. Everything else is narrower, down to 361×226 for Monthly Closing. Each page is sized to its
content, and the ones with a wide grid or several columns of entry boxes sit at the 1264 ceiling
described under [Conventions](#conventions).

Two things about that ceiling are worth knowing before adding a page:

- **1264 is a hard limit, not a preference.** Past the working-area clamp, controls are cut off
  with no error and no scrollbar.
- **`AutoScaleMode.Font` makes the runtime height differ from the designed one.** Every form
  declares `AutoScaleDimensions` of `(6, 13)`, which does not match Arial 8's real metrics, so a
  form designed 680 tall comes up around 703. The width is not affected. A layout check that
  asserts an exact height will therefore fail; check a range, or set `ClientSize` explicitly
  before measuring.

---

## Building and running

**Prerequisites**

- Visual Studio 2010 or later (the solution is Format Version 11.00), or MSBuild alone
- .NET Framework 4.8 developer pack
- The 32-bit Microsoft Jet OLEDB 4.0 provider — included with Windows, no install needed

**Build**

```powershell
msbuild "FinancialBalance\FinancialBalance.csproj" /p:Configuration=Release
```

**Run**

The application opens `Financial Balance.mdb` from `Application.StartupPath` — the folder holding
the executable. Copy a database next to the binary before launching:

```powershell
Copy-Item "Sample Database\Financial Balance.mdb" `
          "FinancialBalance\bin\Release\"
.\FinancialBalance\bin\Release\FinancialBalance.exe
```

Starting with an empty chart of accounts leaves the Daily Input and Monthly Closing menus disabled;
`Main_Form` enables them only after `TblAcctRef` contains at least one row. Set up account types,
currencies, rates and accounts first, then open Daily Input.

> **The project must stay on the `x86` platform target.** Jet OLEDB 4.0 exists only as a 32-bit
> provider, so an `AnyCPU` or `x64` build fails at connect time with a "provider is not registered"
> error on 64-bit Windows.

---

## Configuration

The connection string is **hard-coded in `Mdl1.DB_Connect()`** (`Mdl1.cs:22`) and built from
`Application.StartupPath`. The two `connectionStrings` entries in `app.config` are leftovers from
the Visual Studio data-source designer and are **not read at runtime** — editing them changes
nothing.

The `appSettings` entries, however, **are** read:

| Key | Holds |
| --- | --- |
| `GoogleClientId` | OAuth client id for a Google Cloud *Desktop app* client |
| `GoogleClientSecret` | its secret |
| `PortfolioGoogleSheetName` | what [Portfolio summary](#portfolio-summary)'s Sheet in Drive is called; empty means *Financial Balance ETFs or Stocks Portfolio Investments* |
| `DividendHistoryGoogleSheetName` | what [Dividend history](#dividend-history)'s Sheet is called; empty means *Financial Balance ETFs or Stocks Dividend History* |
| `DividendHistoryCalendarGoogleSheetName` | what [Dividend history calendar](#dividend-history-calendar)'s Sheet is called. It is one Sheet with a tab per period; empty means *Financial Balance ETFs or Stocks Dividend History Calendar* |
| `FinancialHistoricalYearPrefixGoogleSheetName` | the **prefix** of [Financial year historical](#financial-year-historical)'s Sheets — the financial year on screen is added to the end, so each year keeps its own; empty means *Financial Balance ETFs or Stocks Financial Year Historical* |
| `YearlySummaryGoogleSheetName` | what [Yearly summary](#yearly-summary)'s Sheet is called; empty means *Financial Balance Yearly Summary* |
| `ForecastDividendCalendarGoogleSheetName` | what [Forecast dividend calendar](#forecast-dividend-calendar)'s Sheet is called; empty means *Financial Balance ETFs or Stocks Forecast Dividend Calendar* |

All eight ship empty. Until the id and secret are filled in,
[Generate to Google Drive](#generate-to-google-drive) says what it needs and does nothing else
on any of the six pages. The Sheet names are optional and have defaults; each page reads only
its own, so setting one does not affect the others.

The `.mdb` files carry a database password. It is embedded in the source and in `app.config`, so
treat the database as obfuscated rather than protected. **The same goes for the Google client
secret.** For an installed application Google does not treat it as confidential — it cannot be
kept secret in a program the user holds, and the flow's security comes from PKCE and the redirect
check rather than from hiding it — but it is still a credential in a plain text file, sitting
next to one this README already tells you not to rely on.

---

## Implementation notes

Things worth knowing before changing this code.

- **SQL is built by string concatenation almost throughout**, including values typed by the user.
  An apostrophe in an account name is enough to break a query, and the pattern is injectable. Any
  new query should use `OleDbParameter` instead. The one page that does is
  [Ticker historical data](#ticker-historical-data): its `Section_Command` adds each value as a
  `?` placeholder and a parameter, **in the order the placeholders appear** — Jet matches them by
  position and ignores the names, so adding them out of order binds the wrong value to each
  placeholder, and nothing reports an error.
- **One shared static `OleDbConnection`** (`Mdl1.conn`) is opened at startup and reused by every
  form, along with shared static `reader` / `reader2` fields. Nested reads have to use the second
  reader or close the first, and nothing here is thread-safe.
- **No transactions.** A voucher writes to two or three tables in sequence with no rollback, so a
  failure mid-save leaves balances inconsistent with `TblDailyTrans`.
- **`decimal` columns are read through `double`**, which introduces rounding on large IDR figures.
- **Forms are created, shown, and the caller hidden or closed**, so navigating in a loop
  accumulates `Main_Form` instances rather than returning to the existing one.
- **Five pages reach the network**, and only these five: `ETF_Stocks_Price` on either of its
  two price buttons — the one page that talks to **two** hosts, the ASX for its own listings'
  prices and Yahoo for the rest, and for the trade date of an ASX price as well (one extra
  request per ASX ticker, see [Dating an ASX price](#dating-an-asx-price)) — `Setup_ETF_Stocks` on either Yahoo button or
  **Get All Expense Ratio**,
  `Setup_Curr_Rate` on **Get Latest Currency** or **Get All Latest Currency**,
  `ETF_Stocks_Investment_Plan_Top_Holdings` on **Get Top 10 Holding**, and
  `ETF_Stocks_Portfolio_Top_Holdings` on **Get Top 10 Holdings**. The last two make their
  requests through the one shared class, `Holdings_Lookup`. All five force
  TLS 1.2, set a `User-Agent`, and run on the UI thread — the form freezes for the duration.
  The six bulk buttons — **Get Latest Price**, **Get All Latest Currency**,
  **Get All Dividend Yield from Yahoo Finance**, **Get All Expense Ratio** and the two
  top-holdings buttons — make one request per ticker or per currency in sequence, so that
  freeze scales with how many there are; the other three make one each.
  Yahoo's endpoint is undocumented and can change without notice — the `quote` and
  `quoteSummary` endpoints already have, which is why the yield is computed from dividend
  events rather than read from a field. **Get All Expense Ratio** and **Get Top 10 Holding**
  are the two places that do call `quoteSummary`, each by first collecting the cookie and crumb it
  now insists on. Both also talk to a host other than Yahoo, as the price buttons do:
  `asx.api.markitdigital.com`, the research API behind asx.com.au, which is just as
  undocumented. **Get All Expense Ratio** asks it for every ASX ticker's fee. **Get Top 10 Holding**
  asks it only to check an ASX ticker Yahoo calls a share. **Get Top 10 Holding** is also the one
  place that talks to a third host, `www.vanguard.com.au`, for the holdings of a Vanguard ETF Yahoo
  has none for. Those are the requests Vanguard's own fund pages make, no more documented than the
  rest. See [Get All Expense Ratio](#get-all-expense-ratio),
  [When Yahoo calls a fund a share](#when-yahoo-calls-a-fund-a-share) and
  [Vanguard, when Yahoo has nothing](#vanguard-when-yahoo-has-nothing).
- **The older "Flag" naming survives inside the code.** Nothing on screen says Flag any more:
  `Setup_ETF_Stocks_Flag` is displayed as **ETF/Stock Portfolio Code Setup**, and on
  `ETF_Stocks_Purchase` and `ETF_Stocks_Sale` the dropdown is labelled **Portfolio** and the grid column
  **Portfolio Code**. Both edit `TblETFStocksPortfolioCode.Portfolio_Code`. The form class, its
  file and the identifiers `CmbFlagCode`, `OrgFlagCode`, `Set_Default_Flag` and
  `MnETFStocksFlagSetup` were left as they were — searching the code for the on-screen name will
  not find them.
- **`Setup_Activa_Passiva` is displayed as "Asset Liability Setup".** The class, file and the
  `Mdl1.*ActivaPassiva*` posting routines keep the older Indonesian naming, so searching the
  code for the on-screen label will not find them.
- `adodb` is referenced in the project file but **not used by any code** — the reference can be
  dropped. `Microsoft.Office.Interop.Excel` *is* used, by the three pages that export to Excel.

### Super

Superannuation is kept separately from the ETF and stock side of the app: two setup pages under
`Administration` ▸ Super holding the accounts, and one page under `Process` recording a year's
result for each of them.

`TblSuperFund` is a single column, `Name`, and ships with **AustralianSuper** and **UniSuper**.
`Setup_Super_Fund` maintains it: one grid, one box, and Add / Update / Delete.

`TblSuper` holds one row per super account — `Super_Code`, `Name` and `Super_Fund_Name`.
`Setup_Super` shows all three as columns and takes them from a Super Code box, a Name box and a
**Super Fund Name dropdown filled from `TblSuperFund`**, so a super account can only name a fund
that exists.

#### How the two are kept in step

The fund is stored on each super row as **text, not a reference** — there are no foreign keys
anywhere in this database — so the two pages guard the join themselves:

- **Renaming a fund carries its super accounts with it.** `Setup_Super_Fund` counts the rows in
  `TblSuper` naming that fund, asks before going ahead, then updates both tables. Without that,
  renaming would leave those accounts pointing at a fund that no longer exists.
- **A fund still in use cannot be deleted.** The page says how many super accounts name it and
  points at Super Setup. Deleting would leave the same orphans by another route.
- **Duplicate names are refused** on both pages — a fund name in `TblSuperFund`, a `Super_Code`
  in `TblSuper` — since each is what the other side identifies a row by.

Neither table has a key, so `Setup_Super`'s update and delete match on all three of a row's
original values, as the rest of the app does.

---

#### The Super page

`Process` ▸ Super keeps one row of `TblSuperFinancialYear` per super account per financial year.
Two dropdowns narrow the table — **Financial Year** and **Super**, each with an **All** entry
— and the entry area below adds, updates and deletes.

The **Super** filter reads `Name - Super_Fund_Name`, because that is how an account is recognised;
the `Super_Code` behind the chosen entry is what the query actually filters on. The entry area
takes the opposite approach: a **Super Code** dropdown with the name and fund shown beside it as a
label, so what is being typed against is unambiguous.

The table shows fourteen columns. **`Admin_Fee`, `Insurance_Premium`, `Goverment_Tax` and
`Goverment_Tax_Benefit` are stored but not shown there** — they are the workings behind
Investment Profit/Loss rather than results in their own right, and they stay visible in the entry
area where they are typed.

##### What is worked out, and what is typed

Every percentage on the page measures against the same base — **what went into the year**:

```
base = Opening Balance + Contribution + Transfer In
```

A percentage is 0 when that base is not positive, rather than a division by zero.

**Transfer Out is deliberately not part of that base**, and no percentage moves when it
changes: the base is what the fund had to work with over the year, and money transferred out
is not that. It comes off the ending balance and nothing else.

| Field | Where it comes from |
| --- | --- |
| Opening Balance | defaults to the **previous year's Ending Balance for the same account**, and can be typed over — see below |
| Percentage Investment Returns | `Investment Returns / base × 100` — **a label**, never typed |
| Investment Profit/Loss | defaults to `Investment Returns − Admin Fee − Insurance Premium − Goverment Tax + Goverment Tax Benefit`, and can be typed over |
| Percentage Investment Profit/Loss | `Investment Profit/Loss / base × 100` — **a label**, red below zero, green above |
| Total Surplus/Minus | defaults to `Contribution + Investment Profit/Loss`, and can be typed over |
| Percentage Total Surplus/Minus | `Total Surplus/Minus / base × 100` — **a label**, red below zero, green above |
| Ending Balance | defaults to `Opening Balance + Contribution + Transfer In + Investment Profit/Loss − Transfer Out`, and can be typed over |

The three defaults form a chain: correcting the opening balance re-derives the profit, which
re-derives the surplus and the ending balance. **A figure typed by hand stands, but what depends
on it still follows** — override the profit and the surplus and ending balance move with it,
while the profit itself is left as typed. A `Calculating` guard stops the chain firing while a
stored row is being loaded, so **selecting a row shows the figures as they were saved rather than
recomputing them** — an override entered months ago is not silently undone by opening the page.

The percentages are always recomputed from the boxes when a row is written, so a stored percentage
can never disagree with the amounts it was derived from.

##### Money in and money out

Two separate columns record movements of the balance itself, apart from what the fund earned:

- **Transfer In** (`Transfer_In`) — money moved into the account, counted alongside Contribution
  as part of what the year had to work with.
- **Transfer Out** (`Transfer_Out`) — money moved out. It sits immediately before Ending Balance
  in both the table and the entry area, and **subtracts** from the ending balance.

`Transfer_In` was originally called `Transfer`; it was renamed in place, so the rows entered
before the split kept their values and `Transfer_Out` starts at 0 on them.

##### The opening balance carries forward

A super account opens a year on whatever it closed the previous one at, so **Opening Balance is
filled in from the previous year's `Ending_Balance` for the same `Super_Code`** rather than typed
again. It stays editable — the carried figure is a default, not a lock.

The preceding year is **the one whose `End_Date` falls latest before the selected year's
`Start_Date`**, which is the same rule `ETF_Stocks_FY_Reconciliation` uses to carry a portfolio's
opening investment. That year having no row of its own gives **0**, and the lookup deliberately
does *not* then reach further back: a missing year means the balance in between is unknown, not
that it was zero, and a figure silently carried across a two-year gap would be wrong in a way
nothing on the page would show.

**Changing either the entry `Financial Year` or the entry `Super Code` dropdown re-reads it** —
those two dropdowns are what say which row is being entered, so a figure left over from the
previous selection would belong to a different row. That does overwrite anything already typed
into the box. Changing `Currency` does not touch it. The two **filter** dropdowns at the top of
the page do not either; they choose what the table shows, not what is being entered.

Because the opening balance is the base every percentage measures against, re-reading it restates
the rest of the entry area through the same chain.

Selecting a stored row is the one case where the lookup does not run: `Filling` is set while the
row is being loaded, so **a saved opening balance is shown as saved**. A figure entered by hand
months ago — an account opened mid-year, say — is not quietly replaced by today's lookup.

##### One row per account per year

`Financial_Year` and `Super_Code` together identify a row — there is no key on the table — so:

- **Add refuses a second row** for a year and account that already has one, and says to select and
  update the existing one instead.
- **Update matches on the pair the row was loaded with**, and refuses to move a row onto a year and
  account that is already taken, which would otherwise leave two rows the page could not tell apart.
- **Update and Delete both refuse when nothing is selected** rather than guessing which row was meant.

Amounts are typed through the shared numeric filter, so a minus sign cannot be entered: a loss is
expressed by the fees exceeding the returns, not by typing a negative. More than two decimal places
is refused on save.

---

#### The Super Balance & Historical Data page

`Inquiry` ▸ Super Balance & Historical Data is read-only and comes in **two stacked parts**,
both drawn from `TblSuperFinancialYear`:

1. **Where each account stands** — one row per super account, no filters.
2. **One account's history** — two filters and every year that account has a record for.

The two tables are deliberately different widths: three columns stretched across 1300px would be
mostly empty, so the summary sits in 700px and the history takes the full width. Both start at
the same left edge, so the page still reads as one column of content.

##### Part one: where each account stands

Three columns: **Super** (the `Name - Super_Fund_Name` caption), **Financial Year**, and
**Balance** (`Ending_Balance`). Nothing is colour-coded here; there is no profit column to
colour.

##### Which row is "latest"

Each account contributes **the row from the most recent financial year it has a record for**.
That is decided by **`End_Date` in `TblFinancialYear`**, not by the year's name and not by
insertion order: `Financial_Year` is text, and nothing forces those names to sort
chronologically, so ranking them as strings would be wrong the moment a name did not follow the
`yyyy-yyyy` pattern.

Two consequences worth knowing:

- **An account with only an old record still appears**, showing that old year. The page never
  hides an account because its data has not been kept up to date.
- **Accounts can be showing different years**, and the **Financial Year** column is what makes
  that visible — without it, two balances from different years would sit side by side looking
  comparable. The note above the table only counts the accounts.

A `Super_Code` recorded against a financial year but missing from `TblSuper` has no caption to
build, so **the bare code is shown** rather than an empty cell: the figures are real either way,
and a blank line would hide the inconsistency instead of showing it. An account with no financial
year records at all does not appear, since this table's source is `TblSuperFinancialYear`.

##### Part two: one account's history

Two filters sit below the summary table:

- **Financial Year** — **All** plus every `TblFinancialYear.Name`, defaulting to All.
- **Super** — **All** plus the `Name - Super_Fund_Name` caption for each account, defaulting to
  All.

Eleven columns: **Super**, **Financial Year**, Opening Balance, Contribution, Transfer In,
Investment Returns, Percentage Investment Returns, Investment Profit/Loss, Percentage Investment
Profit/Loss, Transfer Out, Ending Balance. The two profit columns are **red below zero and green
above**. `Admin_Fee`, `Insurance_Premium`, the two `Goverment_Tax` fields and the surplus columns
are stored but not shown — they are visible on the `Process` ▸ Super page where they are typed.

Rows come back **`Super_Code` ascending, then financial year descending**, with the year order
taken from **`End_Date`** rather than the year's name, for the same reason part one uses it. A
year missing from `TblFinancialYear` sorts to the bottom of its account rather than to an
arbitrary place in the middle. **With Super on All that ordering groups the accounts in code
order and runs each one's years newest first**, which is the only arrangement in which it is
visible — with a single account selected, the `Super_Code` half of it has nothing to do.

One detail worth knowing: **a `Financial Year` column is included** even though the ten data
columns alone were specified. With either filter on **All** a single account shows several rows
at once, and without the year they would differ only in their amounts, with nothing to say which
year each belonged to.

##### The ampersand in the name

The page's name contains an `&`, which is the one thing a WinForms caption cannot take literally.
The menu entry doubles it (`"&Super Balance && Historical Data"`) and the heading label sets
**`UseMnemonic = false`** — the only label in the app that does. Left alone, a single `&` is read
as the accelerator marker: it disappears and underlines the `H` after it.

---

### Investment plans

`Administration` ▸ ETF/Stock ▸ Investment Plan Setup holds **target allocations**: a named plan,
and the percentage of it each ticker is meant to take. Nothing else reads these two tables yet —
they are reference data, recording an intention rather than anything that has happened.

The page is two sections stacked, each a grid over its own Add / Update / Delete row:

1. **The plans** — `TblETFStocksInvestmentPlan` is a single column, `Name`.
2. **One plan's allocations** — an **Investment Plan** dropdown chooses which plan the table below
   shows, drawn from `TblETFStocksInvestmentPlanAllocation`. Its three columns are Investment
   Plan, Full Ticker and Allocation, the last **written with a per-cent sign** since the stored
   figure is a percentage. The entry row below takes a plan, a `Full_Ticker` from `TblETFStocks`,
   and an allocation through the shared two-decimal numeric filter.

#### Total Percentage

Under the allocation table, **Total Percentage** sums the allocations shown and is **green at
exactly 100, red at anything else** — including at 0, where nothing has been allocated yet. A
plan only means anything once its allocations account for the whole of it.

**Nothing is refused for failing to total 100.** The label is the feedback, not a gate: a plan
part-way through being entered is a normal state, and blocking a save would make it impossible to
build one up a row at a time. (`Setup_ETF_Stocks_Div_Alloc` does refuse, because a diversification
split that does not total 100 would silently distort the pie charts that read it. Nothing reads
these allocations yet.)

#### The diversification charts

Down the right-hand side, **three pie charts** show **what the plan would hold if it were
followed**, one per diversification type, in this order:

| Chart | `Diversification_Type` |
| --- | --- |
| Asset Class | `Asset Class` |
| Geographic | `Geographic` |
| Investment Style | `Investment Style` |

All three appear together, and only when the selected plan **has allocations and they total
exactly 100** — below that the picture would be of a plan that is not finished, and the shares
would not be out of a whole. When they are not shown, a line in their place says what is missing.

They share one calculation. Each ticker's share of the plan is split across that type's values in
the proportions recorded against the ticker on **ETF/Stock Diversification Allocation**:

```
contribution = (Percentage / 100) * Allocation
```

and the contributions are summed per `Diversification_Name`. A ticker allocated 40 % of the plan
and recorded as 70 % equities contributes 28 points to Equities; a second ticker's equities share
adds to the same slice rather than replacing it.

**A ticker with no rows of a given type leaves part of the plan unaccounted for**, and so does one
whose own percentages do not reach 100. That remainder is shown as a grey **`(unallocated)`**
slice rather than being dropped — the same thing `ETF_Stocks_Portfolio_Diversification` does, and
for the same reason: a pie quietly totalling less than 100 would look complete when it is not.
The three charts routinely have **different remainders**, since a ticker classified by asset class
need not be classified geographically. A type with nothing recorded against it at all shows a
single `(unallocated)` slice — which is the honest answer, and says the classification is missing
rather than hiding the chart.

The whole of `TblETFStocksDiversificationAllocation` is read in **one query** and combined in
memory, rather than one query per type or per ticker: OleDb cannot hold two readers open on the
same connection, and the table is a few dozen rows. A row of some other diversification type is
read past rather than charted.

The three stack in a **scrolling** column, as `ETF_Stocks_Portfolio_Diversification`'s three do —
three pies do not fit a column of any sensible height. Each is drawn a little narrower than that
page's (410 rather than 440) so they clear the panel's vertical scrollbar instead of provoking a
horizontal one as well.

#### How the two tables are kept in step

An allocation names its plan as **text, not a reference** — there are no foreign keys anywhere in
this database — so the page guards the join itself, the same way `Setup_Super_Fund` does for
super funds:

- **Renaming a plan carries its allocations with it.** The page counts them, asks before going
  ahead, then updates both tables. Without that, renaming would leave them naming a plan that no
  longer exists.
- **A plan that still has allocations cannot be deleted.** The page says how many and points at
  the section below. Deleting would leave the same orphans by another route.
- **Duplicate plan names are refused**, and so is **the same ticker twice in one plan** — a
  repeated ticker would make the total meaningless.

Neither table has a key. A plan is identified by its `Name`; an allocation by its plan and ticker
together, and its update and delete match on all three of a row's original values.

The entry section's plan dropdown **follows the one above the table**, so an allocation is added
to the plan being looked at rather than to whichever was last left selected. It can still be
changed by hand to file a row against a different plan.

---

### Forecast dividend allocation

`Inquiry` ▸ ETF/Stock ▸ ETF/Stock Forecast Dividend Allocation asks the question the
[calendar](#forecast-dividend-calendar) does not: **not what the portfolio will pay, but what
a given amount of money would.** Build a list of tickers and amounts, and it says what that
mix yields.

**Nothing is stored.** The list lives only while the page is open, the way
[Investment plan by amount](#investment-plan-by-amount) and the two calculator pages work —
it is a question about money not yet invested, so there is nothing yet to record. It reads
`TblETFStocks` and writes nothing.

#### Building the list

A **Full Ticker** dropdown from `TblETFStocks`, an **Investment Amount** box, and
**Add** / **Delete** / **Clear All**. **Add doubles as Update**: a ticker can only be in the
list once, so naming it again changes its amount rather than adding a second line for it.
Clicking a line copies it back into the boxes, so an amount can be corrected or the line
removed without finding the ticker in the dropdown again. Clear All asks first.

A line with no ticker, a zero amount or an empty amount is refused rather than added — the
amount box takes digits and a decimal point only, through `Mdl1.NumericKeyPress`.

#### What the table says

| Column | Derivation |
| --- | --- |
| `Full Ticker` | as picked |
| `Investment Amount` | as typed |
| `Yield` | `TblETFStocks.Distribution_Dividend_Yield` for that ticker |
| `Distribution/Dividend per year` | `Investment Amount x Yield / 100` |
| `Percentage from Whole` | `Investment Amount / Total Investment Amount x 100` |

**The yield is held as a percentage figure** — `4.25` means 4.25 % — so it is divided by a
hundred before it multiplies the money, exactly as
[the calendar](#forecast-dividend-calendar) reads it. Taken literally as a multiplier it
would report a 3.30 % holding as returning 330 times what was put in.

The yields are read **once per redraw, not once per line**, and read afresh each time — so a
yield changed in [ETF/Stock Setup](#etfstock-setup) shows here without reopening the page. A
ticker with no yield on record counts as paying nothing rather than being left out, and the
note says how many such lines are in the list: the money is still allocated, so it still
belongs in the shares and in the total.

#### The four totals

| Total | Derivation |
| --- | --- |
| `Total Investment Amount` | sum of `Investment Amount` |
| `Total Distribution/Dividend per year` | sum of `Distribution/Dividend per year` |
| `Total Distribution/Dividend per month` | `Total Distribution/Dividend per year / 12` |
| `Yield` | `Total Distribution/Dividend per year / Total Investment Amount x 100` |

The last is the **weighted average** of the yields above it — a ticker pulls the figure
towards itself in proportion to the money put into it, which a plain average of the column
would not do.

> **`per month` is a year spread evenly, not what any month will actually pay.** A quarterly
> payer contributes nothing in two months of three and three months' worth in the third.
> When each ticker pays is [the calendar](#forecast-dividend-calendar)'s question; this page
> answers how much, not when.

---

### Forecast dividend calendar

`Inquiry` ▸ ETF/Stock ▸ ETF/Stock Forecast Dividend Calendar answers one question: **what is
this portfolio due to pay me, and when.** One row per holding — its **Current Amount** and
**Yield**, then one column per month for the next twelve, in the holding's own currency, then
that holding's **Total (AUD)** — with a totals row along the bottom, in AUD (see
[Currencies](#currencies-the-holdings-own-totals-in-aud)).

Current Amount and Yield sit in front of the months they produce, so a row that pays an
unexpected amount can be traced back to the two figures behind it without leaving the row.

**It reads `TblETFStocksPurchase`, `TblETFStocksPrice`, `TblETFStocks`,
`TblETFStocksDistributionDividend`, `TblETFStocksPortfolioCode` and the currency tables
`TblCurrCode` and `TblCurrRate`, and writes nothing.**

#### Which holdings are in view

The **Portfolio** dropdown and the **Main Only** checkbox are
[Portfolio Summary](#portfolio-summary)'s, doing exactly what they do there — the same
`Is_Sold = False` rule, the same `Portfolio_Code` filter, and the same
`In (select … where [Is_Main] = True)` subquery behind Main Only, which excludes a purchase
with no portfolio at all since it belongs to no main one. There is no **Full Ticker**
dropdown: this page is always the whole portfolio broken down by ticker.

Holdings come from one grouped read, and **Total Unit** and **Total Investment** underneath
are the sums of those two columns. **Total Current Amount** is beside them, being what the
forecast is actually derived from:

```sql
select Full_Ticker, Max([Currency]) as Curr, Sum(Unit) as TotUnit,
       Sum(Real_Total_Cost_Base) as TotInv
  from TblETFStocksPurchase
 where Is_Sold = False  …  group by Full_Ticker order by Full_Ticker
```

#### How a month's figure is arrived at

Four steps, per holding:

```
current amount =  Sum(Unit)  x  latest Price on record
yearly amount  =  current amount  x  Distribution_Dividend_Yield / 100
per payment    =  yearly amount  /  payments per year
placed by      =  stepping forward from the last payment actually received
```

`Distribution_Dividend_Interval` decides both the step and how many payments a year there
are — `Monthly` 1 and 12, `Quarterly` 3 and 4, `Half Yearly` 6 and 2, `Yearly` 12 and 1.

**The yield is applied to what the holding is worth today, not to what it cost.** That is
the basis the yield itself is quoted on — [Get Dividend Yield from Yahoo Finance](#get-dividend-yield-from-yahoo-finance)
divides a year of distributions by the *current price* — so applying it to the current value
is what makes the two agree. Applying it to the cost base instead would give a *yield on
cost*, which reads low for any holding that has risen since it was bought.

The price is the latest row in `TblETFStocksPrice` for that ticker, the same
`select top 1 … order by Price_Date Desc` read [Portfolio Summary](#portfolio-summary)
makes. Prices are per ticker rather than per portfolio, so the same figure serves whichever
portfolio the holding sits in.

#### The calendar part

What makes this a calendar rather than a flat twelfth of the year is where each payment
lands. The last `Pay_Date` on record for the ticker is the anchor, and the run steps forward
from there by the interval until it reaches the window:

> A quarterly payer that last paid in July is due again in October, then January, April and
> July — not in the month the page happens to be opened.

The anchor is taken across **all** portfolios, not just the one in view, because when a
holding pays is a property of the holding rather than of the bucket it sits in.

The window opens on the **current** month, not the one after.

#### What is already on record beats what is worked out

A distribution is usually entered **when it is declared, not when the cash lands**, so the
window routinely already holds real figures for this month and the next. Those are read
straight out of `TblETFStocksDistributionDividend` — summed per month, narrowed by the same
portfolio filter as everything else — and a month that has one **shows it instead of a
forecast**. Recorded months are drawn in blue and counted in the note, because when the
question is why a month reads the way it does, the difference between a figure that is
known and one that is worked out is the whole answer.

> Without this the page stepped straight past its own data. A monthly payer recorded as
> paying on the 10th of this month anchored the run to this month, so the projection began
> next month and *this* month came out blank — with the payment sitting in the database all
> along. One recorded next month left both months empty.

#### When there is nothing to anchor to

A holding that has never paid has no month to step forward from. Rather than start the run
at whichever month the page happens to be opened, it falls on a **standard cycle** — a base
month, and every step from it. **Which base month depends on the ticker's exchange suffix**
as well as its interval:

| Interval | Suffix `AX` | No suffix | Any other suffix |
| --- | --- | --- | --- |
| `Monthly` | every month | every month | every month |
| `Quarterly` | January, April, July, October | **March, June, September, December** | January, April, July, October |
| `Half Yearly` | January, July | January, July | January, July |
| `Yearly` | **July** | January | January |

**The suffix is what says which market the holding is on.**
[ETF/Stock Setup](#etfstock-setup) writes `Exchange_Suffix` as `None`, or leaves it empty,
for a holding that is not on a local exchange — `GOOGL` rather than `A200.AX` — so a ticker
with no suffix is a US one. Each column is the cycle that holdings of that sort which *do*
have a history actually pay on, which is what makes it the right default rather than a
guess: a holding with no history lines up with its peers instead of sitting a month or two
out from all of them.

**Two of the rows differ, and each for its own reason:**

- **Quarterly with no suffix.** US companies pay quarterly on March, June, September and
  December. An Australian fund distributing for quarters ending those same months pays the
  month *after* each, which is the January cycle — so the two sit a month apart, and a US
  holding put on the local cycle would be wrong in every quarter.
- **Yearly on the ASX.** A fund that distributes only once a year does it **after the
  Australian financial year closes on 30 June**, so July is where that single payment goes.
  January would put it half a year out, which for a once-a-year payer is as wrong as the
  forecast can be.

The rest keep January. A monthly payer pays every month whichever month it is counted from,
so the base makes no difference to it, and nothing says a half yearly holding keeps to a
cycle of its own. An `Exchange_Suffix` left **empty** counts the same as `None`, since the
setup page treats the two alike when it builds `Full_Ticker`; any other suffix is neither
`AX` nor absent, so it falls through to January throughout.

> **A payment on record still wins.** This is the fallback, not an override: the moment a
> holding has anything in `TblETFStocksDistributionDividend` the run steps forward from that,
> and the table above is not consulted at all. The two rarely disagree — a suffix-less
> quarterly holding that really does pay in March, June, September and December lands on
> those months either way once it has a history, and so does an ASX yearly payer that really
> does pay in July — and where they do disagree, what was actually paid is the better answer.
> The cycle only decides where a holding sits before it has paid anything.

#### What cannot be forecast

Two things leave a holding shown as `-` right across rather than as a forecast of zero —
nothing to go on is not the same as nothing to expect:

| | Why |
| --- | --- |
| **No price on record** | there is nothing for the yield to be a percentage *of* |
| **No yield or no interval** in [ETF/Stock Setup](#etfstock-setup) | there is no rate, or no schedule to spread it over |

Either way **what is known is still shown**: the row keeps its Current Amount and its Yield,
and only the months read `-`. A holding with a yield but no price shows `-` for Current
Amount as well, since that is the figure that is missing.

An unpriced holding still counts towards **Total Unit** and **Total Investment**, but not
towards **Total Current Amount** — the same treatment, and the same caveat, that
[Portfolio Summary](#portfolio-summary) applies to its own current-value total.

Separately, a holding that has **never paid** has no month to anchor to, so its run falls on
the standard cycle for its interval and its exchange, set out
[above](#when-there-is-nothing-to-anchor-to). It is still forecast; only its timing is a
default rather than its own.

The note under the grid counts all three cases, alongside a standing reminder of what the
figures rest on.

#### Currencies: the holding's own, totals in AUD

A holding is shown **in its own currency**, the `Currency` it was bought in, and every
**total is in Australian Dollar**:

| Figure | Currency |
| --- | --- |
| a holding's **Current Amount** and its twelve **months** | its own: SCHD reads `US$454.34`, `US$3.34` a quarter |
| a holding's **Total (AUD)**, the last column | **AUD**, its twelve months added up in its own currency and then converted. SCHD's US$13.36 reads `$20.14` |
| the **Total (AUD)** row along the bottom: Current Amount, every month, and the total | **AUD**, each holding's figure converted before it is added, so AUD and USD are never summed as they stand |
| **Total Investment**, **Total Current Amount**, **Grand Total Dividend** under the grid | **AUD**, each holding's converted first |
| **Total Unit**, **Yield**, **Grand Total Yield** | not money; Grand Total Yield is AUD over AUD |

Because one grid now holds more than one currency, amounts carry their currency: AUD (or a blank
`Currency`, which has always meant AUD) reads `$1,234.56`, USD `US$1,234.56`, and anything else
puts the code after the figure, `1,234.56 EUR`. Before this a US-dollar row and an Australian one
both read `$`.

The conversion is the one [Portfolio summary](#portfolio-summary) makes: `TblCurrRate` holds IDR per
unit, so `AUD = amount × rate(currency) ÷ rate(AUD)`, at **this month's rate** for every figure,
each rate read once per refresh before any data is. A holding is converted out of its purchase
`Currency`, the currency its row is shown in. A currency with nothing in `TblCurrRate` is counted
unconverted and named in the note under the grid, not passed off as converted. The note also says
which figures are in which currency and the rate month.

#### The totals

The per-month totals are a **row inside the grid**, labelled **Total (AUD)**, bold on a grey band,
rather than twelve labels underneath. There is one figure per month and only the grid knows where
each month's column has ended up, so anything else would have to be kept in step with the column
widths by hand. It is the one grid in the app that carries its own totals row; every other page
has few enough totals to put them in labels. **Grand Total Dividend (Next 12 Months)** is both the
last cell of that row and a label below. It is the sum of the **Total (AUD)** column, so it is in
AUD; the twelve monthly totals, also converted, add up to it within a cent or so of rounding. The
totals row carries the Current Amount total too, in AUD, but leaves **Yield** blank: a yield is a
rate, not something a column of them adds up into.

**Grand Total Yield** is the last of the five labels:

```
Grand Total Yield  =  Grand Total Dividend  /  Total Investment  x  100
```

Note the denominator: **this one is measured against cost, not against current value**, so
it is a yield *on cost* and normally reads lower than the per-ticker Yield column beside it,
which is quoted on today's price. The two answer different questions — what the money you
put in is returning, against what the holding yields today.

#### Generate Excel and Generate to Google Drive

Both buttons sit before **Back** and follow
[the rules every export shares](#excel-exports): one `Build_Sheet` behind both, every cell
written as text, an empty table refused, and the form's own name leading the file name —
`ETF_Stocks_Forecast_Dividend_Calendar_<timestamp>_<portfolio>_<main only>.xlsx`.

The sheet carries the portfolio, the Main Only setting, when it was generated, the note, the
five aggregates, and then the grid exactly as displayed — including its own totals row, which
comes across as the last line and is banded like the header. **The basis note travels with
it**: a forecast read on its own, away from the screen that says what it rests on, is easily
mistaken for a statement of fact.

The Drive button writes to **one Sheet, reused** — named by
`ForecastDividendCalendarGoogleSheetName`, falling back to *Financial Balance ETFs or Stocks
Forecast Dividend Calendar*. Unlike [Financial year historical](#financial-year-historical)
there is no prefix and nothing to vary by: the forecast is of the portfolio as it stands, so
each run should replace the last rather than leave a file per day behind.

---

### Investment plan by amount

`Inquiry` > ETF/Stock > ETF/Stock Investment Plan by Amount asks the same question
[ETF/Stock Investment Plan](#applying-an-investment-plan) does — what mix would this money
buy — from the other end. There you pick a stored plan and give it an amount; here you type
an amount against each ticker and the plan falls out of it.

**It reads `TblETFStocks` and `TblETFStocksDiversificationAllocation`, and writes nothing.**
There is no table behind the list: the question is about money not yet invested, so what is
typed lives as long as the page is open, the way the two calculator pages work. Closing it
loses the figures, which is the intended trade rather than an oversight — a plan worth
keeping belongs in [Investment Plan Setup](#investment-plans).

| Column | Holds |
| --- | --- |
| `Full Ticker` | picked from `TblETFStocks` |
| `Investment Amount` | what was typed against it |
| `Allocation` | that amount ÷ the total of every amount, as a percentage |

**Add doubles as Update.** A ticker can only be in the mix once, so naming it again changes
its amount rather than adding a second line for it; clicking a line copies it back into the
boxes so the amount can be corrected or the line removed without hunting through the
dropdown again. Every amount is re-shared against the new total on each change, so the
allocations always add to 100.

#### The three pies

The same three the plan pages draw, by the same calculation: each ticker's share of the money
is split across that type's values in the proportions recorded against the ticker, and the
contributions are summed per name.

```
contribution = (Percentage / 100) * Allocation
```

> **The one difference is when they appear.** On the plan page the allocations are read from
> a stored plan and have to total exactly 100 before anything is drawn, since a half-finished
> plan would make a pie out of shares that are not out of a whole. Here the allocations are
> worked out from the amounts, so they total 100 by construction — the charts appear as soon
> as there is any money in the list, and the note beside them says so until there is.

A ticker with no rows of a given type, or one whose own percentages fall short of 100, leaves
part of the money unaccounted for; that shows as a grey `(unallocated)` slice rather than a
pie quietly totalling less than 100.

> The pies stack in a **`FlowLayoutPanel`**, not a plain `Panel`. A plain one gives every
> chart the same position and draws them on top of each other, which looks exactly like a
> panel scrolled to the last one.

---

### Applying an investment plan

`Inquiry` ▸ ETF/Stock ▸ Investment Plan takes a plan from
[Investment plans](#investment-plans) and works out **what putting a given amount of money in
would come to**. It is read-only — nothing on it writes anywhere.

Choosing a plan fills the first table, **Full Ticker** and **Allocation**, and the note above it
says how many allocations there are and what they total. Below that, **Investment Amount** takes a
figure through the shared two-decimal numeric filter, and the second table shows the same tickers
with an **Amount**:

```
Amount = (Allocation * Investment Amount) / 100
```

each rounded to the cent. **Total Investment Amount** is **the Amount column added up**, not the
figure typed in: rounding each row to the cent can leave the two a cent or so apart, and what sits
under a column should be that column's total. They agree exactly whenever the allocations total
100.

The **same three diversification pies** the setup page draws appear down the right-hand side, from
the same rows and by the same calculation — including the same rule that they appear only once the
plan's allocations total exactly 100. **The two tables and the amounts do not wait for that**: a
plan part-way through being built still shows its allocations and what they would come to, and
only the charts hold back, since their shares would not be out of a whole.

Typing in the amount recalculates the second table alone. The allocations and the charts depend on
the plan, not the amount, so they are left as they are.

#### The Excel export

**Generate to Excel** writes one sheet holding both tables and the total, named:

```
<form name>_yyyyMMdd_HHmmss_<investment plan>_<investment amount>.xlsx
```

The form's own `Name` leads, as on every other export — taken from `this.Name` rather than typed
out, so it cannot drift from the form it belongs to. The date and time are separated by an
underscore here, unlike the other exports' unbroken `yyyyMMddHHmmss`. An export with nothing on
screen is refused rather than writing an empty workbook, and every cell is written as **text** for
the reason given under [Excel exports](#excel-exports).

---

### Investment plan top holdings

`Inquiry` ▸ ETF/Stock ▸ ETF/Stock Investment Plan Top Holdings takes a plan from
[Investment plans](#investment-plans) and answers **which companies the plan actually ends up
owning** once each fund is looked through. It is read-only: nothing on it writes to the database.

On the left, the **Investment Plan** dropdown fills the same **Full Ticker** / **Allocation** table
as [Applying an investment plan](#applying-an-investment-plan), and the note above it gives how many
allocations there are and what they total. On the right, the **Get Top 10 Holding** button beside the
dropdown fills the top holdings table.

> **The looking-through lives in one shared class, `Holdings_Lookup`,** which this page and
> [Portfolio top holdings](#portfolio-top-holdings) both call. Everything below, from Yahoo, the ASX
> check and Vanguard to look-through tickers and how companies are matched, applies to both pages
> alike. The pages differ only in where the tickers and their shares come from: the plan's
> allocations here, and the portfolio's holdings there.

#### Get Top 10 Holding

The button takes the plan's **Full Ticker** and **Allocation** rows and asks Yahoo Finance about each
ticker. It uses the same `quoteSummary` endpoint, cookie and crumb as
[Get All Expense Ratio](#get-all-expense-ratio), with the `quoteType` and `topHoldings` modules.

- **A fund** (an ETF, ASX or US) answers with its own top holdings, normally ten, and each one's
  weight in the fund.
- **A share** (`quoteType` `EQUITY`) has no holdings. It is counted as the company itself, at 100 %
  of its allocation.
- **A ticker with a [Look-Through Ticker](#look-through-ticker)** set in ETF/Stock Setup is not
  asked about at all. The look-through ticker is asked instead, and its holdings are used at this
  ticker's allocation. **Held Through** then reads e.g. `JPEQ.AX via JEPQ 6.99 %`, and the note
  says how many tickers were looked through this way.

##### When Yahoo calls a fund a share

Yahoo files some ASX funds as `EQUITY`, among them `JPEQ.AX` and `VVLU.AX`, and returns no holdings
for them. Taken at its word, the page would count the whole fund as **one company** at its full
allocation and push a real company out of the ten. So when Yahoo says *share* about a ticker with
the `AX` suffix, the page asks the ASX research API whether it is one. It uses the same
`key-statistics` request and the same test as [Get All Expense Ratio](#get-all-expense-ratio): a
fund always carries a `nav` and a company never does.

| Yahoo says | ASX `nav` | Treated as |
| --- | --- | --- |
| `EQUITY` | absent, e.g. `BHP`, `CBA` | a share: the company itself at 100 % |
| `EQUITY` | present, e.g. `JPEQ`, `VVLU` | a fund Yahoo has no holdings for. **Vanguard is asked next** (below). If Vanguard has no holdings for it either, it is **not looked through** and is listed in the note as *Yahoo Finance lists no holdings for … it reports this fund as a share*, with a pointer to the Look-Through Ticker setting |
| `EQUITY` | the ASX does not answer | a share, since Yahoo's word is all there is |

The check is skipped for tickers without the `AX` suffix and for look-through tickers. A
look-through ticker was chosen by hand, so if it turns out to be a share, it is taken as that
company.

##### Vanguard, when Yahoo has nothing

Vanguard Australia publishes the holdings of every one of its ETFs on its own site, and the page
reads them there. That is the issuer's own figure, and it covers funds Yahoo does not, such as
`VVLU.AX`.

It applies to a ticker with the `AX` suffix, asked about directly (not through a look-through
ticker), **only when Yahoo has failed for it**. That means Yahoo did not recognise it, listed no
holdings for it, could not be reached, or called it a share when the ASX says it is a fund. Funds
Yahoo does cover, VAS included, stay on Yahoo.

1. **Is it one of Vanguard's?** The page reads Vanguard's list of its ETFs once per click, and only if
   some ticker needs it:
   `https://www.vanguard.com.au/personal/api/products/personal/funds/etf`. That gives each ETF's ASX
   code (`tradingSymbols.TICKER`) and its Vanguard id (`portId`): `VVLU` → `8202`, `VAS` → `8205`,
   37 ETFs in all. A code not in the list belongs to another issuer, and the ticker is reported with
   Yahoo's reason alone. Nothing needs setting up: the id is found from the ASX code.
2. **Its top ten holdings:**
   `https://www.vanguard.com.au/personal/api/data/products/holdings/<portId>?limit=10`, the same
   request the Holdings tab on Vanguard's fund page makes. Each item carries `ticker`, `name` /
   `longName`, `marketValPercent` (already a percentage, `0.58` for 0.58 %), `countryCode` and an
   `effectiveDate`.

**Held Through** then reads e.g. `VVLU.AX via Vanguard 0.58 %`. The note ends with *From Vanguard :
VVLU.AX as at 30-Sep-2026*. Vanguard updates some funds monthly (VAS, VGS) and others quarterly
(VVLU), so the date is worth reading.

Vanguard gives **the bare exchange code**: `BHP`, not Yahoo's `BHP.AX`. So that a company met
through a Vanguard fund and a Yahoo one is the same row, the code is written the way Yahoo writes
it where the country says which exchange:

| `countryCode` | Symbol used | Matched to other sources by |
| --- | --- | --- |
| `AU` | code + `.AX`, e.g. `BHP.AX` | symbol, then name |
| `US` | code as is, e.g. `CRM` | symbol, then name |
| anything else | code as is, e.g. `SHEL` | **name only**, since a bare code names no exchange and could belong to a different company elsewhere |

Like Yahoo's and the ASX's, Vanguard's addresses are the ones its own pages use, not a published
service, and can change without notice. When Vanguard cannot be reached the ticker is reported as
not looked through, with both Yahoo's reason and Vanguard's.

##### Funds inside funds

A fund of funds lists funds, not companies. `DHHF.AX` holds `VTI` 40.43 %, `A200.AX` 37.95 %, `SPDW`
15.01 % and `SPEM` 6.61 %, and none of those is a company. So once every ticker has answered,
every holding is checked: **is it a fund itself?** Any that is gets swapped for its own top holdings,
each at the parent's weight times its own:

```
weight in the holding = fund's weight in the holding × company's weight in the fund / 100
```

Apple is 6.70 % of VTI and VTI is 40.43 % of DHHF, so Apple counts as 2.71 % of DHHF. Because the
companies come out under their own symbols, `BHP.AX` inside DHHF's A200 **merges with** the
`BHP.AX` of an A200 or VHY held directly.

- **One request finds the funds.** Yahoo's batch quote endpoint,
  `https://query1.finance.yahoo.com/v7/finance/quote?symbols=<list>&fields=quoteType`, with the same
  cookie and crumb, answers for up to 50 symbols at a time. A holding Yahoo calls `ETF` or
  `MUTUALFUND` is a fund. Each fund found then costs one `quoteSummary` request for its holdings,
  once per click however many tickers hold it.
- **Level by level, three deep at most.** A fund found inside a fund is checked again at the next
  level. A fund is never opened inside itself, and the `MaxNesting` cap of 3 keeps any loop finite.
- **Skipped:** holdings matched by name only (a Vanguard code with no exchange), and a share standing
  in for itself.
- **Held Through** shows the route, e.g. `DHHF.AX via VTI 2.80 %`. The weight there is the company's
  share of the holding (DHHF), not of VTI. With a Look-Through Ticker as well, the route reads
  `X via LOOKTHROUGH > FUND`.
- **The note** names the funds inside funds that were opened (*VTI, A200.AX, SPDW, SPEM*). It also
  names any holding Yahoo calls a fund but lists no holdings for. Such a holding is **counted as it
  is**, since a share of something unnamed beats dropping the money. In practice it is the odd
  foreign share Yahoo misfiles, such as `000660.KQ` (SK Hynix) inside SPEM.
- **If the batch check fails**, nothing is taken to be a fund, the holdings stay as they are, and
  the note says the check could not be made.

The top-ten-per-fund limit applies at every level, so a fund of funds contributes the top ten of each
of its funds.

Each company's allocation in the plan is then

```
Allocation = ticker's Allocation in the plan × company's weight in that ticker / 100
```

**added up across every ticker that holds it**. So `BHP.AX` held through both `VAS.AX` and
`A200.AX` is one row. A company is found **by symbol first, then by name**. Names are compared with
case and punctuation ignored and a trailing legal form dropped (`Inc`, `Corp`, `Co`, `Ltd`,
`Limited`, `PLC`, `AG`, `SA`, `NV`, `SE`, `ASA`, `AB`, `SpA`, `LLC`). So *Texas Instruments Inc* and
*TEXAS INSTRUMENTS INC.* are one company, while *Alphabet Inc Class A* and *Class C* stay two. The
ten largest are shown, largest first:

| Column | Holds |
| --- | --- |
| **Rank** | 1 to 10 |
| **Symbol** | the company's symbol, Yahoo's form where it can be had, e.g. `BHP.AX`, `TXN` |
| **Company** | its name as the first source to list it gives it |
| **Allocation** | its share of the whole plan, from the formula above |
| **Held Through** | each ticker it comes from, with its weight in that ticker, e.g. `VAS.AX 11.19 %, A200.AX 11.78 %` |

The note above the table says how many companies were found in all, what the ten add up to as a
share of the plan, and how many of the plan's tickers answered. Any ticker that could not be looked
through is listed with the reason: Yahoo does not recognise it, lists no holdings for it, reports a
fund as a share, or could not be reached, and Vanguard had nothing either. That ticker is left out
of the figures rather than guessed at. When any ticker came from Vanguard, the note also gives the
date its holdings are as at.

> **Each fund contributes only its top ten holdings**, from Yahoo or Vanguard. A company
> that sits lower down in some fund is missing that part of its weight, so the figures are a floor
> for each company, not its exact look-through weight. Companies outside every fund's top ten do not
> appear at all.

The table is **cleared whenever a different plan is chosen**, since what it shows belongs to the plan
it was looked up for. Each click asks again, one request per ticker on the UI thread, plus the
Vanguard list and one Vanguard request per ticker that needs them. The page freezes until it
finishes, and its buttons and dropdown are disabled meanwhile.

> **A Vanguard fund like `VVLU.AX` rarely moves the ten.** It holds around 930 companies and its
> largest is under 0.6 %, so its top ten come to about 5 % of the fund. Even at 10 % of a plan, its
> biggest company is about 0.06 % of the plan. Looking it up mostly makes the result complete.

#### The Excel export

**Generate to Excel** writes one sheet: the plan, the two notes, the allocation table, then the top
holdings table. It is refused until **Get Top 10 Holding** has filled the table, since the holdings
are the point of the page. The file is named

```
ETF_Stocks_Investment_Plan_Top_Holdings_yyyyMMddHHmmss_<investment plan>.xlsx
```

with every cell written as **text** for the reason given under [Excel exports](#excel-exports).

---

### Portfolio top holdings

`Inquiry` ▸ ETF/Stock ▸ ETF/Stock Portfolio Top Holdings answers **which companies the portfolio you
hold today actually owns** once each holding is looked through, as a share of the portfolio and in
dollars. It sits after Portfolio Diversification on the menu (Alt+G), and is read-only: nothing on
it writes to the database.

#### The holdings

The top half is [Portfolio summary](#portfolio-summary) cut down to what the look-through needs. It
uses the same query, the same rules and the same AUD conversion, so the two pages agree to the cent:

| Control | What it does |
| --- | --- |
| **Portfolio** and **Main Only** | Exactly as on Portfolio Summary: descriptions shown, codes filtered on, Main Only ticked when the page opens and narrowing the dropdown as well as the rows. |
| **Full Ticker** | `All`, or one ticker the portfolio holds. Choosing one narrows the table and the look-through to that holding. Its row still shows its **Percentage from whole portfolio**, but its top holdings are measured against **that ticker alone**: each company's percentage and AUD are of the ticker's own Total Current Amount (see below). The note says so. |

| Column | Is |
| --- | --- |
| Full Ticker | the holding |
| Total Unit | `Unit` summed over its unsold purchases |
| Total Investment | `Real_Total_Cost_Base` summed, in AUD |
| Current Price | the latest `TblETFStocksPrice`, in AUD |
| Total Current Amount | `round(Total Unit × Current Price, 2)` |
| Percentage from whole portfolio | its Total Current Amount ÷ the whole portfolio's × 100, the same figure as Portfolio Summary's column of that name |

Under the table: **Total Investment**, **Total Current Amount** and **Percentage from whole
portfolio** for what is in view (100.00 % on `All`), then the currency line. Only unsold
purchases count. A holding with no price on record shows `-` for its derived columns. It has no
current amount, so it has nothing to spread and is **not looked through**; the note says how many
there are, and names any currency with no rate on record.

#### Get Top 10 Holdings

The button beside **Full Ticker** sends each priced holding in view to `Holdings_Lookup` with two
figures: a share and its **Total Current Amount**. Everything described under
[Get Top 10 Holding](#get-top-10-holding) then applies: Yahoo, the ASX check for funds Yahoo calls
shares, Vanguard for its own ETFs, Look-Through Tickers, matching by symbol then name, funds inside
funds, and the top-ten-per-fund limit. What the share is depends on **Full Ticker**:

| Full Ticker | Share sent for each holding | So Allocation (%) is | And Allocation (AUD) is of |
| --- | --- | --- | --- |
| `All` | its **Percentage from whole portfolio** | the company's share of the **whole portfolio** | the whole portfolio's Total Current Amount |
| one ticker | **100 %**, the ticker taken as the whole | the company's **weight in that ticker** | **that ticker's own** Total Current Amount |

On `All`, each company comes back with

```
Allocation (%)   = Σ  holding's Percentage from whole portfolio × company's weight in it / 100
Allocation (AUD) = Σ  holding's Total Current Amount            × company's weight in it / 100
```

summed over every holding that has the company. With one ticker chosen there is only that one
holding, so the formulas reduce to

```
Allocation (%)   = company's weight in the ticker
Allocation (AUD) = ticker's Total Current Amount × company's weight in it / 100
```

For example, with `NDQ.AX` chosen, Apple shows **8.18 %** and **$44.84**: 8.18 % of NDQ.AX's
$548.03, not 0.80 % of the whole portfolio. A fund of funds works the same way: `DHHF.AX` chosen
shows BHP at 4.17 % of DHHF (through its A200).

The ten largest by percentage are shown:

| Column | Holds |
| --- | --- |
| **Rank** | 1 to 10 |
| **Symbol** | the company's symbol, Yahoo's form where it can be had |
| **Company** | its name |
| **Allocation (%)** | its share of the whole portfolio on `All`, or of the chosen ticker |
| **Allocation (AUD)** | the same share in dollars of the matching Total Current Amount |
| **Held Through** | each holding it comes from, with its weight there, e.g. `NDQ.AX 8.02 %, JPEQ.AX via JEPQ 6.99 %` |

The two allocation columns are the same weights applied to two totals, so **Allocation (AUD) ÷
the Total Current Amount in view** always equals **Allocation (%)**: the portfolio's on `All`, the
ticker's when one is chosen. The note above the table says which, then gives the
coverage: how many companies, what the ten add up to, how many holdings answered, any looked
through a Look-Through Ticker or taken from Vanguard (with its as-at date), and which were not
looked through and why.

Under the table, between **Generate to Excel** and **Back**, two totals add up the ten rows shown:

| Label | Adds up | Answers |
| --- | --- | --- |
| **Total Allocation (%)** | the **Allocation (%)** column | how much of the portfolio, or of the chosen ticker, these ten companies make up, e.g. 46.69 % of NDQ.AX |
| **Total Allocation (AUD)** | the **Allocation (AUD)** column | how much money that is, e.g. $255.80 of NDQ.AX's $548.03 |

Each row is taken as displayed, rounded to two places, before it is added, so each total is its
column as you see it. The coverage note's *together … %* is worked out the same way and always
matches **Total Allocation (%)**. On `All` both totals are of the whole portfolio, and with one
ticker chosen they are of that ticker. They read 0.00 % and $0.00 until the button has been clicked.

The table and its totals are **cleared whenever Portfolio, Main Only or Full Ticker changes**, since
they belong to what was in view when they were looked up.

> **A fund of funds such as `DHHF.AX` is opened all the way down to companies** (see
> [Funds inside funds](#funds-inside-funds)). Its VTI, A200, SPDW and SPEM are each looked through,
> so `BHP.AX` reached through DHHF's A200 is the same row as `BHP.AX` from the A200 you hold
> yourself, and Held Through shows both, e.g. `A200.AX 11.00 %, DHHF.AX via A200.AX 4.17 %`.

#### The Excel export

**Generate to Excel** writes one sheet: the filters, the notes and currency line, the three totals,
the holdings table, then the top holdings table. A bold **Total Allocation** line under that table
carries the two totals in the Allocation (%) and Allocation (AUD) columns. Like the plan page, it
is refused until **Get Top 10 Holdings** has filled the table. The file is named

```
ETF_Stocks_Portfolio_Top_Holdings_yyyyMMddHHmmss_<Portfolio>_<Yes|No for Main Only>_<Full Ticker>.xlsx
```

with every cell written as **text** for the reason given under [Excel exports](#excel-exports).

---

### The tax deductable interest calculator

`Calculator` ▸ Tax Deductable Interest Calculator answers: **an interest rate on paper, taxed
how, leaves what rate.** It reads its bands from `TblTaxAllocation` and writes nothing;
everything else comes from what is typed into it.

**Every figure on this page is a percentage.** There is no money anywhere on it, and that is
deliberate: what these rates are worth in currency depends on the balance behind them, which
the page does not ask for and cannot know. Ask it what 5.50 % becomes after tax and it
answers 3.9187 %, which holds whatever the balance is.

#### Bands, not one rate

Interest is rarely all taxed alike. Part of it can fall in one bracket and part in the next,
or part be held in one name and part in another — so the page takes a **list of bands**
rather than a single rate. Each band is a **Tax Percentage** and the **Allocation** of the
interest taxed at it:

```
Allocated Interest  =  On Paper Interest  x  Allocation / 100
Tax                 =  Allocated Interest x  Tax Percentage / 100

Real Interest       =  On Paper Interest  -  sum of every band's Tax
```

So **5.50 %** with 60 % of it at 32.5 %, 25 % at 37 % and 15 % untaxed:

| Tax Percentage | Allocation | Allocated Interest | Tax |
| --- | --- | --- | --- |
| 32.50 % | 60.00 % | 3.3000 % | 1.0725 % |
| 37.00 % | 25.00 % | 1.3750 % | 0.5088 % |
| 0.00 % | 15.00 % | 0.8250 % | 0.0000 % |

1.5813 % in tax, leaving **3.9187 %**.

#### Two places for what is typed, four for what is worked out

`Tax Percentage` and `Allocation` show the two places they were typed at. Everything derived
shows **four**, because each of those figures is a rate multiplied by two more rates and two
places would throw away most of what is left: a 5.50 % rate with 15 % of it taxed at 32.5 %
comes to 0.2681 %, which two places would round to 0.27 and a list of bands would then fail to
add up.

Each band's tax is rounded to four places **before** it is summed, so `Total Tax` is exactly
the sum of the column above it rather than close to it — the same rule every total in this
application follows.

#### Up to a hundred, and no further

The bands divide up one lot of interest, so **their allocations cannot come to more than
100 %**. An Add that would push the total past it is refused, and the message says how much
is left to allocate rather than just that it will not fit.

The check ignores the band being changed, which is what lets a band be *enlarged*: without
that, taking a 15 % band to 20 % would be measured against a total that already counted its
own 15 %, and refused.

**Less than 100 % is allowed**, and means what it says: the unallocated share is taxed at
nothing, so Real Interest comes out higher than a fully allocated list would give. The note
under the entry area says how much is unallocated, because an unfinished list still produces
a Real Interest and it would otherwise look like an answer rather than a part-worked sum.

#### Where the bands come from

The list is **loaded from `TblTaxAllocation` when the page opens**, so it starts on the real
split rather than on an empty grid that has to be retyped every time. That table is
maintained by [Tax Allocation Setup](#tax-allocation-setup), which is the only place the
bands are kept.

**Nothing typed on this page is written back.** The loaded list can still be added to,
changed and cleared — trying something is what a calculator is for — but those edits live
only as long as the page does. **Reload** puts the stored bands back after a what-if, which
is the way out of a Clear All that was not meant. The note under the entry area says so on
every redraw: the figures are only as good as the bands behind them, and neither where they
came from nor the fact that they are not being saved is otherwise visible.

With the table empty the page opens empty, exactly as it did before it had a source.

#### Working the list

**Add doubles as Update**, keyed on the rate: a rate can only be in the list once, so naming
it again changes how much of the interest is taxed at it rather than adding a second line.
Two lines at the same rate would only ever be one line at the sum of their allocations.
Clicking a line copies it back into the boxes, so an allocation can be corrected or the line
removed without the rate having to be retyped exactly. Clear All asks first.

A rate outside 0 to 100, an allocation of zero, and an empty box in either are refused. **A
rate of zero is not** — a tax-free threshold is a real band, and leaving it out would drop
its share from the allocation total.

Changing **On Paper Interest** redraws the whole page rather than waiting for a button: it
is the figure every other number is a share of, so nothing on screen survives a change to it.

The four totals are **On Paper Interest**, **Total Allocation**, **Total Tax** (red) and
**Real Interest** (green, and set larger — it is the answer the page exists for). All but
`Total Allocation` are rates; that one is a share of the interest, which is what makes it the
one percentage on the page that is not measured in interest.

---

### The before tax interest calculator

`Calculator` ▸ Before Tax Interest Calculator is
[the page above](#the-tax-deductable-interest-calculator) asked backwards: **a rate left
after tax, taxed how, needs what rate to start with.** Same bands, same entry area, same
refusals, same percentages-throughout rule — only the direction differs, which is why the
two pages are laid out identically.

It loads its bands from `TblTaxAllocation` the same way, carries the same **Reload**, and
writes back no more than the other one does — see
[where the bands come from](#where-the-bands-come-from).

#### Why it inverts at all

What the bands take does not depend on the rate. Each band takes its allocation of whatever
the rate is and is taxed at its own percentage, so the share they take together is a
constant — and a sum that only multiplies by a constant can be divided back:

```
after   =  before - sum(before x Allocation x Tax Percentage)
        =  before x (1 - K)        where K = sum(Allocation x Tax Percentage)

before  =  after / (1 - K)
```

`K` is what the note under the entry area calls *the bands take n % of the whole*. With the
60 / 25 / 15 split of the page above it is 28.75 %, so **3.9187 % after tax needs 5.4999 %
before it** — which is the rate that page started from.

With no bands at all `K` is zero and the answer is the rate typed in, which is right: no tax,
nothing to gross up.

#### When there is no answer

If **the whole of the interest is allocated at 100 %**, `K` is 1 and the division is by zero.
That is not a defect to guard against but a real answer: everything is taxed away whatever
the rate before tax was, so no rate produces the one asked for. Before Tax Interest, Total
Tax and the two computed columns all read `-`, and the note says why.

Anything short of that is fine — 100 % tax on *half* of it just means the other half has to
carry the whole result, and the answer doubles.

#### Which figure gets rounded

The answer is rounded to four places **once**, and every band is worked off the rounded
figure — so the `Allocated Interest` column adds to exactly the Before Tax Interest shown
beneath it. Carrying full precision into the bands instead left that column summing to
5.5000 against an answer of 5.4999, which reads as a bug in the page rather than as rounding.

> The cost lands at the other end: taking the tax back off the answer can come out a
> ten-thousandth from the rate that was typed in — 3.9186 against 3.9187 above. That is
> unavoidable once a rate is shown to four places at all, and it is the less visible of the
> two, since it takes a subtraction to notice where a column that does not add up is there on
> the face of it.

---

### The compound interest calculator

`Calculator` ▸ Compound Interest Calculator is one of **the two pages that touch no data at
all** — it reads nothing, writes nothing, and works only on what is typed into it. (The other is
[the dividend snowball calculator](#the-dividend-snowball-calculator).) It is modelled on the
[MoneySmart compound interest calculator](https://moneysmart.gov.au/budgeting/compound-interest-calculator).

Six inputs: **Initial Deposit**, **Regular Deposit**, **Deposit Frequency** (Daily, Weekly,
Fortnightly, Monthly, Annually), **Compound Frequency** (Monthly, Annually), **Number of Years**
and **Annual Interest Rate**. Below them, four figures — Initial Deposit, Regular Deposits, Total
Interest and Total Savings — and beside them a **stacked column per year** showing the three
parts of the balance as it grows.

Across the bottom, the same run again as a **table, a row per year**:

| Column | What it holds |
| --- | --- |
| `Year` | 1 upwards |
| `Regular Deposits` | everything deposited **up to and including** that year |
| `Yearly Deposits` | that year's figure less the year before's — for year 1, measured from nothing |
| `Total Interest` | all the interest earned up to that year |
| `Yearly Interest` | the same step, year on year |
| `Total` | what the balance stands at that year's end |

The two running columns are what the chart's bands are drawn from, so the table and the chart are
always the same run read two ways, and the last row's figures are the four totals on the left.
Every row's `Total` is the initial deposit plus both running columns.

Deposits go in at a flat rate, so `Yearly Deposits` is the same every year; interest compounds, so
`Yearly Interest` grows.

#### How it works it out

Interest is added at the compound frequency; deposits go in at their own frequency, counted into
whichever compounding period they fall in:

```
periods            = years x compounds per year
rate per period    = annual rate / compounds per year
deposit per period = regular deposit x deposits per year / compounds per year

each period:  balance = balance x (1 + rate per period) + deposit per period
```

with a year of 365 days, 52 weeks or 26 fortnights. Two conventions are worth stating, because a
calculator that picks the other one gives different figures for the same inputs:

- **A deposit arrives at the end of its period** and earns nothing in the period it lands in —
  the ordinary-annuity convention. Assuming deposits arrive at the start would show more interest.
- **Deposits finer than the compounding are pooled**, not compounded separately. Weekly deposits
  with annual compounding go in as one yearly sum, since interest is only worked out once a year.

So the figures track MoneySmart's closely but need not agree to the cent, depending on the
conventions that site uses.

`Total Interest` is what is left once the deposits are accounted for — `balance - initial -
contributed` — so the four figures always add up, and the chart's three bands always sum to the
balance at that year's end.

#### The limits, and how they are said

**Number of Years is 1 to 50 and must be whole**; **Annual Interest Rate is 0 to 20 %**. Amounts
cannot be negative, which the shared numeric filter already prevents by refusing a minus sign.

The page **recalculates on every keystroke**, so a rejected input is reported **in the note above
the totals, in red** rather than in a message box — a dialog per character would be unusable. When
an input is refused the totals are cleared and no chart is drawn, so nothing stale is left on
screen looking like an answer.

---

### The dividend snowball calculator

`Calculator` ▸ Dividend Snowball Calculator is the other page that **touches no data at all**. It
projects what a dividend income grows to when the portfolio is contributed to, the yield itself
grows, and the dividends are either ploughed back in or taken out.

Ten inputs. Down the left: **Starting Portfolio Value**, **Contribution Amount**, **Contribution
Frequency** (Daily, Weekly, Fortnightly, Monthly, Annually) and, as percentages, **Annual Increase
in Contribution** and **Starting Dividend Yield**. Down the right: **Annual Dividend Growth Rate**,
**Portfolio Growth Rate**, **Dividend Reinvested** (Yes or No), **Time Horizon** in whole years and
**Target Annual Dividend Income**.

Below them, **a row per year up to the time horizon**:

| Column | What it holds |
| --- | --- |
| `Year` | 1 upwards |
| `Starting Balance` | last year's `Ending Balance`; for year 1, the Starting Portfolio Value |
| `Yearly Contribution` | the contribution amount at its frequency, stepped up each year by the annual increase |
| `Total Investment` | `Starting Balance` + `Yearly Contribution` |
| `Yearly Dividend Yield` | the starting yield, stepped up each year by the dividend growth rate |
| `Gross Dividend` | `Total Investment` x `Yearly Dividend Yield` |
| `Reinvested` | the gross dividend when reinvesting, otherwise nothing |
| `Taken as Cash` | the gross dividend when not reinvesting, otherwise nothing |
| `Ending Balance` | see below |

`Reinvested` and `Taken as Cash` are the same figure sent one way or the other, never both — the
dropdown decides which column it lands in, and only the reinvested one feeds back into the
portfolio. That feedback is the snowball.

Beneath the table, five figures: **Total Contribution** (every `Yearly Contribution` added up),
**Portfolio Value** (the last year's `Ending Balance`), **Annual Gross Dividend** (the last year's
`Gross Dividend`), **Monthly Gross Dividend** (a twelfth of it) and **Years to reach Target Annual
Dividend Income**.

#### How it works it out

A year at a time, each year starting where the last one ended:

```
Yearly Contribution   = Contribution Amount x times a year x (1 + increase) ^ (year - 1)
Total Investment      = Starting Balance + Yearly Contribution
Yearly Dividend Yield = Starting Dividend Yield x (1 + dividend growth) ^ (year - 1)
Gross Dividend        = Total Investment x Yearly Dividend Yield
Ending Balance        = Starting Balance x (1 + growth)
                      + (Yearly Contribution + Reinvested) x (1 + growth / 2)
```

with a year of 365 days, 52 weeks or 26 fortnights, as on the compound interest calculator.

The two halves of `Ending Balance` carry **different rates on purpose**. The balance held all year
earns the portfolio growth rate in full; the contributions and any reinvested dividend arrive
spread through the year, so they earn half of it. That is the usual half-year convention, and the
page states the formula in the note above the table so the figures can be checked against it.

**Years to reach Target Annual Dividend Income** is the first year whose `Gross Dividend` covers
the target. The table stops at the horizon, but the question asked is how long it takes, so the
same model is stepped on past it and the answer is marked `(beyond the horizon)` when it lands
there. Leave the target blank and the figure reads `-`. A target the projection never covers reads
`Not reached within N years`, where N is how far it got: a reinvested dividend on a yield that is
itself growing outruns what a `decimal` can hold well inside a century, and the search stops there
rather than taking the page down with it.

#### The limits, and how they are said

**Time Horizon is 1 to 50 years**, matching the compound interest calculator, and its box takes
**digits only** — a year count has no decimal point, so it uses its own keypress filter rather than
the shared numeric one. The four percentages are **0 to 100 %**. Every other box takes digits and a
decimal point through the shared filter, which already refuses a minus sign. **Target Annual
Dividend Income is the one input that may be left blank.**

As on the compound interest calculator, the page **recalculates on every keystroke**, so a refused
input is reported **in the note above the table, in red** rather than in a message box, and the
table and all five figures are cleared so nothing stale is left looking like an answer.

---

### The superannuation calculator

`Calculator` ▸ Superannuation Calculator is the [MoneySmart superannuation
calculator](https://moneysmart.gov.au/how-super-works/superannuation-calculator) built into
the app: **what will be in super at retirement, in today's money.** Sixteen inputs in two
columns, one headline, six figures that reconcile to it, a year-by-year table and a stacked
column per year. It reads and writes nothing.

#### The inputs

**You and your super**

| Input | Range |
| --- | --- |
| **Age** | 18 to 75, whole years |
| **Retirement Age** | 60 to 75, and more than Age |
| **Income per Year** | up to 1,000,000, before tax and before super |
| **Super Balance** | up to 5,000,000, what is in it now |
| **Employer Contribution** | 10.5 to 25 % |
| **Before-tax Contribution** | salary sacrifice, per year |
| **After-tax Contribution** | per year |
| **Concessional Cap** | per year; the after-tax cap is four times it |

**Your fund, and what it is assumed to do**

| Input | Range |
| --- | --- |
| **Investment Option** | Cash, Conservative, Moderate, Balanced, Growth, High Growth, Other |
| **Super Return** | 0 to 20 % a year, net of tax and investment fees |
| **Contribution Fee** | 0 to 10 % of what goes in |
| **Admin Fee per Year** | 0 to 1,000 |
| **Admin Fee** | 0 to 5 % of the balance |
| **Insurance per Year** | 0 to 10,000 |
| **Rise in Cost of Living** | 0 to 10 % a year |
| **Rise in Living Standards** | 0 to 10 % a year |

The page opens on a worked example rather than on nothing — 30 years old retiring at 67 on
100,000 with 50,000 already there, a Balanced fund, and MoneySmart's own defaults of 12 %
employer contribution, 59.00 and 0.11 % admin, 599.00 insurance, a 2.50 % cost of living and
a further 1.20 % of living standards, against a concessional cap of 32,500. Type over any
of it; every box redraws the page as it is typed.

**Investment Option and Super Return drive each other.** Picking an option fills the rate in —
3.70, 4.90, 5.70, 6.10, 6.40 and 6.80 for the six — and typing a rate of your own is what
`Other` means, so the dropdown follows the box rather than arguing with it. Pick an option
again and the rate goes back to that option's.

#### Everything is in today's dollars

A balance forty years out is unreadable in the dollars of that year, so the whole projection
runs in today's. The Super Return is typed as a nominal rate and deflated once, at the start:

```
rise    d = (1 + cost of living) x (1 + living standards) - 1
return  r = (1 + super return) / (1 + d) - 1
```

The two rises **compound rather than being added** — they are two separate escalations, so
the default 2.50 % and 1.20 % come to 3.73 % a year, not 3.70 %, and a 6.10 % fund is
2.28 % in today's money. The note says all three figures so the deflation is never implicit.

Income, fees and insurance are then **held level** for the whole projection. That is the same
assumption twice over: MoneySmart indexes its dollar fees, and takes wages to rise with the
cost of living and living standards together — which is exactly what `d` is. In today's
dollars neither moves.

#### One year at a time

```
employer          = income x employer rate
concessional      = employer + before-tax, up to the cap
contributions tax = concessional x 15 %
after-tax         = what is typed, up to four times the cap
contribution fee  = (concessional + after-tax) x contribution fee rate
net in            = concessional - tax + after-tax - contribution fee

average balance   = opening balance + net in / 2
earnings          = average balance x r
percentage fee    = average balance x admin fee rate
closing balance   = opening + net in + earnings - admin - insurance - percentage fee
```

Contributions are taken to **arrive evenly through the year**, which is what the half of
*net in* in the average balance says: a year's contributions earn half a year's return.
Assuming they all land on day one would show more and on the last day less, and neither is
truer than the other.

**The employer part counts against the cap first.** It arrives whether or not it is wanted,
so it is the salary sacrifice that has to give way: sacrificing 40,000 against a 32,500 cap
with 12,000 coming from the employer puts **20,500** in, not 32,500, and the note says the
cap turned some of it away.

#### The six figures reconcile to the headline

```
  Super Balance Now
+ Employer Contributions
+ Your Extra Contributions
- Contributions Tax
- Fees and Insurance
+ Investment Earnings
= Super Balance at Retirement
```

That is not a presentational grouping, it is the loop above added up — and it holds to the
cent. So does the chart: the three stacked parts of each column are the balance there is now,
what the contributions added once tax and every fee came off, and what the earnings added,
and the last column stacks to the same number as the headline. The table's last row is that
number too.

> **The year rows are kept unrounded and rounded only when they are printed.** Rounding each
> year to the cent as it was worked out left the chart's columns three cents short of the
> headline after thirty-seven of them — a difference nobody could see on a chart, and one
> there was no reason to carry.

The x axis is pinned to the ages actually plotted and ticked every few years **from the first
of them**, so the first column and the retirement age both carry a label. Left to choose, the
axis picks round numbers of its own and labels ages with no column standing under them.

#### What it does not model, and says so

The note under the inputs runs to three lines, and the last is a scope statement:

> Division 293 tax, the government co-contribution and the low income super tax offset are
> not included.

Each of those needs thresholds the page does not ask for, and guessing at them would make the
answer worse rather than better. The first two lines say how long the projection runs and at
what rate once the rise is taken off, that contributions are taxed at 15 %, and that fees,
insurance and income are held level — plus a sentence for each cap that turned something away.

Everything that can be refused is refused **in the note, in red**, rather than in a dialog:
the page recalculates on every keystroke, and a message box per character would be unusable.
A retirement age at or below the age typed reads *there is nothing to project*, and the
answer, the six figures, the table and the chart are all cleared so nothing stale is left
looking like a result.

---

### Property Summary

`Inquiry` ▸ Property ▸ Property Summary is one property read end to end. It writes nothing: it
reads [`TblProperty`](#property-setup), [`TblPropertyPurchase`](#property-purchase) and
[`TblPropertySale`](#property-sale) for the single `Property_Id` picked, and lays them out as
labels rather than a grid, because there is only ever one row of each to show.

It runs in three columns - **Purchase**, **Ongoing**, **Sale** - and the middle one adds up
three more tables, which do have many rows each.

**Property Id** is the same dropdown the purchase and sale pages carry, with the property's name
beside it so an id never has to be recognised on its own. It opens on the **first property in the
list** rather than on the blank, so the page has something on it the moment it is reached. The
blank stays at the top for a deliberate nothing-selected, and is all there is to pick when no
property has been set up yet.

**Address** is `Address`, `Suburb`, `State` and `Post_Code` run together with single spaces. A
part left empty is dropped rather than spaced over, so a property with no unit number does not
read with a hole in it.

#### What is worked out rather than stored

Twelve of the figures are not columns anywhere — they are added up as the page is drawn:

| Shown as | Worked out from |
| --- | --- |
| **Purchase Other Cost** | `Building_Pest_Inspection_Cost` + `Settlement_Cost` + `Other_Cost` |
| **Total Purchase Cost** | **Stamp Duty** + **Purchase Conveyancing Cost** + **BA Cost** + **Purchase Other Cost** — what the purchase cost *on top of* the price itself, so the price is not counted twice when the profit subtracts both |
| **Sale Other Cost** | `Settlement_Cost` + `Other_Cost`, from the sale row |
| **Total Sale Cost** | **Sale Conveyancing Cost** + **Sale Agent Cost** + **Sale Other Cost** — which comes to `Conveyancing_Cost` + `Sale_Agent_Cost` + `Settlement_Cost` + `Other_Cost`. What selling cost, the price it fetched aside |
| **Sold Profit/Loss** | **Sold Price** − **Purchase Price** — what the sale alone returned, with none of the costs on either side and nothing of what the property made while it was held. That is what separates it from the net figure below |
| **Percentage Sold Profit/Loss** | **Sold Profit/Loss** ÷ **Purchase Price**, as a percentage, so it reads as the return on the purchase itself. `0.00 %` when the purchase price is zero |
| **Ongoing Rental Profit/Loss** | `Profit_Loss` on [`TblPropertyRentalIncome`](#property-rental-income), added up for this property |
| **Bank Expense** | `Total_Expense` on [`TblPropertyRentalBankExpense`](#property-rental-bank-expense), added up |
| **Other Expense** | `Expense` on [`TblPropertyRentalExpense`](#property-rental-expense), added up |
| **Grand Total Ongoing Profit/Loss** | **Ongoing Rental Profit/Loss** − **Bank Expense** − **Other Expense** — what holding the property has made or cost so far |
| **Net Profit/Loss per Percentage Ownership** | (**Percentage Ownership** ÷ 100 × (**Sold Price** − **Total Sale Cost**)) + **Grand Total Ongoing Profit/Loss** − (**Percentage Ownership** ÷ 100 × (**Purchase Price** + **Total Purchase Cost**)) — what this owner made on the property: their share of what selling it returned and of what buying it cost, plus what holding it made along the way |
| **Percentage Net Profit/Loss per Percentage Ownership** | **Net Profit/Loss per Percentage Ownership** ÷ (**Percentage Ownership** ÷ 100 × **Purchase Price**), as a percentage — against this owner's share of the price paid, so it reads as the return on what this owner actually put in. `0.00 %` when that share is zero, which it is when either the price or the ownership percentage is |

All four — **Sold Profit/Loss**, **Percentage Sold Profit/Loss**, **Net Profit/Loss per
Percentage Ownership** and **Percentage Net Profit/Loss per Percentage Ownership** — are
coloured the way every other profit figure in the app is
— red below zero, green above it, plain black at exactly zero — through the same
`Colour_Label` shape the [portfolio summary](#portfolio-summary) uses.

**The two sit next to each other deliberately.** **Sold Profit/Loss** is the pair of prices and
nothing else, which is the figure most people mean by "what did we make on it". **Net Profit/Loss per Percentage Ownership**
is that same sale carrying both sets of costs and every year of rent, interest and rates. Read
together they say how much of the headline gain the costs and the holding actually accounted for;
either one alone is a partial answer.

#### The ongoing half

The **Ongoing** column is what the property has earned and cost while it is held, as opposed
to what buying or selling it came to. Each figure is one table's column added up for this
property, so unlike the other two sections it is reading many rows rather than one.

**It is always shown**, sold or not - a property earns and costs whether or not it has been
sold, and a property with nothing recorded against it reads `$0.00` rather than blank, which
is a different statement from the sale half being hidden.

**Bank Expense and Other Expense are red whatever they come to**, rather than coloured by
sign like the rest. They are costs: a large one is not good news the way a large rental
profit is, and green against it would read as though it were. The rental result and the
ongoing total keep the usual rule - green above zero, red below it, black at exactly zero.

> **The share applies to buying and selling, not to the ongoing figures.** A half-owned
> property returns half of what it sold for over half of what it cost, so both of those
> sides are taken at **Percentage Ownership**. The ongoing rent, interest and expenses are
> already only this owner's own - they are entered as what was received and paid, not as
> the whole property's - so they come in whole rather than being halved a second time. At
> 100 % ownership the figure is exactly what it was before the share was introduced, which
> is the cheapest way to see that nothing else moved.

> **The percentage divides by the share too, not by the whole price.** Both halves of it
> are this owner's: their share of what the property made, over their share of what it
> cost. On a half-owned property the amount halves but the percentage does not - it is
> the return on what this owner put in, which is the question the figure is there to
> answer. At 100 % ownership it reads exactly as it did before the share existed.

> **Net Profit/Loss carries the ongoing total, and is named for it.** It used to be called
> **Profit/Loss** and was the sale against the purchase alone, which answered "what did buying
> and selling it come to" rather than "what did this property make" — years of rent, interest
> and rates sat outside it. Adding them in was the right figure under the wrong name, so it is
> now **Net Profit/Loss per Percentage Ownership**, with the percentage beneath it dividing that figure by
> the purchase price. The older, simpler reading has not been lost: it is **Sold Profit/Loss**,
> shown in its own right directly under **Sold Price**.

#### The sale half

The sale block — its header and all eleven rows — is **hidden outright until the property has been
sold**, rather than standing empty. Whether it is sold is the presence of a `TblPropertySale` row
and nothing else, the same rule [Property Sale](#property-sale) sets out.

A property can also carry a sale row with no purchase row, which neither entry page prevents.
There is then nothing to subtract, and a profit worked out against zero would read as the whole
sale price earned. All four profit figures show `-` and the note says why, rather than printing
numbers that are arithmetically true and factually nonsense.

#### Formatting

Money carries a `$` with thousands grouped to two places through the shared `Mdl1.FormatAmt`, a
negative reading `-$1,234.56` rather than `$-1,234.56`. Dates are `dd-MMM-yyyy`, parsed out of the
stored `yyyyMMdd` by the same `Long_Date` the purchase page uses, and a date that is blank or
malformed shows as nothing rather than as a placeholder. **Percentage Ownership**,
**Percentage Sold Profit/Loss** and **Percentage Net Profit/Loss per Percentage Ownership** read `62.50 %` — a share rather than an amount, so no dollar sign.

---

### Property Rental Expense

`Process` > Property > Property Rental Expense records what a property cost to hold, one row
per expense, in `TblPropertyRentalExpense` - joined to [`TblProperty`](#property-setup) by
`Property_Id`.

| Field | Type | Holds |
| --- | --- | --- |
| `Property_Id` | Number | which property; joins `TblProperty` |
| `Type` | Short Text(50) | a `Name` from [`TblPropertyRentalExpenseType`](#property-rental-expense-type-setup) |
| `Description` | Short Text(100) | what the charge was |
| `Paid_Date` | Short Text(8) | `yyyyMMdd` |
| `Currency` | Short Text(3) | a code from [`TblCurrCode`](#reference-data) |
| `Expense` | Decimal(22,2) | what it cost |

`Expense` is **`DECIMAL(22,2)` created through ACE DDL**, and `Type`, `Description` and
`Currency` are all reserved words in Access, so every column is bracketed.

**Type is a dropdown, not a box.** It is filled from
[`TblPropertyRentalExpenseType`](#property-rental-expense-type-setup), so a type cannot be
spelled two ways across two records and a new kind of expense is added on its setup page
rather than by typing it here. The type is stored **by name**, which is why that setup
page's rename has no dependents to carry yet but will once rows here refer to one.

**Paid Date** uses the same arrangement as Daily Input and the purchase and sale pages:
three dropdowns and a `..` beside them that opens a `MonthCalendar`, bounded to the years
the year dropdown carries, opening on the date already entered or on today when there is
none. Picking a day fills the three dropdowns and hides the calendar again. It is stored
`yyyyMMdd` and listed as `dd-MMM-yyyy`, newest first - a plain string sort being the same as
a date sort.

> **What identifies a record.** This table has no id of its own, so a record is its
> `Property_Id`, its `Type` and its `Paid_Date` together - that triple is what Update and
> Delete match on, and Add refuses a second row with the same one. Two expenses of the same
> type on the same day for the same property therefore cannot both be recorded; they have to
> go in as one line, or a day apart. If that ever needs to change the table wants an
> AutoNumber key, and the page wants to carry it on the row rather than the triple.

Descriptions are free text, so an apostrophe in one is doubled on the way in rather than
left to cut the statement in half - as on
[Property Rental Bank Expense](#property-rental-bank-expense).

The note line under the list carries both the count and what the listed expenses come to, so
the page answers the question it is usually opened for without a separate total beside it.

---

### Property Rental Bank Expense

`Process` > Property > Property Rental Bank Expense is the other side of
[Property Rental Income](#property-rental-income): what the borrowing behind a property cost
in `TblPropertyRentalBankExpense`, joined to [`TblProperty`](#property-setup) by
`Property_Id`. A month can carry **as many records as the bank made charges** - two loans on
one property, or an annual package fee landing in the same month as the interest.

| Field | Type | Holds |
| --- | --- | --- |
| `Id` | AutoNumber, **primary key** | handed out by the database; never written by the page |
| `Property_Id` | Number | which property; joins `TblProperty` |
| `Month` | Short Text(6) | `yyyyMM` |
| `Description` | Short Text(50) | what the charge was |
| `Currency` | Short Text(3) | a code from [`TblCurrCode`](#reference-data) |
| `Interest` | Decimal(22,2) | what the loan cost that month |
| `Bank_Fee` | Decimal(22,2) | what the bank charged on top |
| `Total_Expense` | Decimal(22,2) | `Interest` plus `Bank_Fee`, filled in but typeable over |

The money columns are **`DECIMAL(22,2)` created through ACE DDL**, not DAO `CreateField`,
which silently produces a BigInt and would round each of them to whole dollars.

> **`Month`, `Description` and `Currency` are all reserved words in Access**, so every column
> here is bracketed rather than only the ones that have to be.

> `Description` is the first free-text field on any of these pages, so it is also the first
> that can carry an apostrophe. Access reads one as the end of a string, so it is doubled on
> the way in - a bank statement line reading `Bank's monthly charge` would otherwise cut the
> statement in half.

The page is built like [Property Rental Income](#property-rental-income): a **Property Id**
dropdown with no blank entry, opening on the first property with its name beside it, and the
list running that property **newest month first**, read back as `MMM-yyyy`. Within a month
the rows come back in the order they were entered, by `Id` - they would otherwise arrive in
whatever order the database felt like, and jump about as they were edited. The entry area
runs in two columns rather than one, since there are seven fields rather than five.

> **A record is its `Id`, and nothing else.** It began as its property and its month
> together, which is precisely what stopped a second charge in one month being entered. The
> AutoNumber replaces that: two rows can now agree on every other column and still be told
> apart, so Add refuses nothing, and Update and Delete name the one row they mean rather
> than everything that matches its month. Existing rows were numbered as the column went in.

> `Id` is left out of the page's field list, which is what both the insert and the update
> are built from: the database hands the number out, and the page only ever reads it back.

**Total Expense is filled in but typeable over**, exactly as Profit/Loss is on the income
page: `Interest` plus `Bank_Fee` as those are entered, replaced by anything typed into it,
and filled in again if either of the other two moves. It is the one box here that accepts a
minus sign, since a refunded month reads as a credit. Loading a record shows the **stored**
figure rather than re-deriving it.

Under the entry area sits **Grand Total Expense**, the Total Expense column added straight
down for whichever property is showing. Unlike Profit/Loss on the income page it is **not
coloured**: a cost is a cost, and green for a large one would read as good news.

---

### Property Rental Income

`Process` > Property > Property Rental Income is what a property earns while it is held,
in `TblPropertyRentalIncome` - **one row per property per month**, joined to
[`TblProperty`](#property-setup) by `Property_Id`.

| Field | Type | Holds |
| --- | --- | --- |
| `Property_Id` | Number | which property; joins `TblProperty` |
| `Rental_Month` | Short Text(6) | `yyyyMM` |
| `Currency` | Short Text(3) | a code from [`TblCurrCode`](#reference-data) |
| `Income` | Decimal(22,2) | what it let for that month |
| `Expense` | Decimal(22,2) | what that month cost |
| `Profit_Loss` | Decimal(22,2) | `Income` less `Expense`, worked out rather than typed |

The money columns are **`DECIMAL(22,2)` created through ACE DDL**, not DAO `CreateField`,
which silently produces a BigInt and would round each of them to whole dollars - the same
reason the other money tables are built that way.

> `Rental_Month` is **Short Text(6)**, not the Short Text(4) the page was specified with.
> Four characters cannot hold a month and a year together, so there would be nothing to
> render as `MMM-yyyy`. Six matches `TblMonthlyTrans.Trans_Month`, which is the shape every
> other month in the database already has.

> **`Currency` is a reserved word in Access.** An unbracketed one fails with a bare "syntax
> error in INSERT INTO statement" that names nothing, so every column here is bracketed
> rather than only the ones that have to be - the rule `TblProperty` is already written
> under, for `Name`, `Address` and `State`.

#### The list

Picking a **Property Id** lists that property one month per row, **newest first**.
`Rental_Month` is stored `yyyyMM`, so a plain string sort is the same as a date sort, and is
read back as `MMM-yyyy` - a list running twelve rows a year reads better abbreviated than it
does through the shared `Mdl1.toLongMonth`, which spells the month out.

Amounts carry a `$` with thousands grouped to two places. **Profit/Loss is coloured** - green
above zero, red below it, plain black at exactly zero - in the grid and again on the entry
area below it.

#### The entry area

The dropdown carries **no blank first item**, unlike the purchase and sale pages: this page
is one property's months rather than a list of every property, so it always has one selected
and opens on the first. Rental Month is a month and a year dropdown opening on **the month
just gone**, which is the one usually being entered, and the year list runs from next year
back to 1990 rather than the three years the shared `Mdl1.Fill_Month` offers.

**Profit/Loss is filled in, but typeable over.** As `Income` and `Expense` are entered it is
written as `Income` less `Expense`, so the common case needs no typing at all. Entering a
figure by hand replaces it and that figure is what gets stored - a month can carry something
neither column accounts for. Changing `Income` or `Expense` afterwards fills it in again,
since the two figures it was derived from have moved and the old answer no longer belongs to
anything; typing in the box after that is what makes an override stick.

It is the one amount box on the page that **accepts a minus sign**. The shared
`Mdl1.NumericKeyPress` admits digits, a decimal point and backspace, which is right for
rent and for costs, neither of which can be negative - but a loss can be, so this box
filters through a signed variant that lets a minus through once, and only at the front.

Loading a record back shows the **stored** figure rather than re-deriving it, which would
quietly undo an override the moment the row was looked at again.

#### The total underneath

A single aggregate sits between the entry area and the buttons: **Total Profit/Loss**, the
Profit/Loss column added straight down, so what is under the table and what is in it can
never disagree. It follows the **Property Id** dropdown rather than the entry area, since
that dropdown is what decides which months are listed - picking a different property
recalculates it, and a property with no months at all reads `$0.00`.

It is coloured the way every other profit figure in the app is: green above zero, red below
it, plain black at exactly zero. The note saying how many months are showing moves along the
row to sit beside it rather than under it.

A record is identified by **its property and its month together**. Add refuses a month that
property already has, Update refuses to move a record onto a month that does, and Delete asks
first. Changing the Property Id dropdown reloads the list and clears the entry area, so
nothing from the previous property is left selected underneath it.

---

### Property Sale

`Process` ▸ Property ▸ Property Sale is [Property Purchase](#property-purchase) the other way
round, and is built the same way: `TblPropertySale`, **one row per property**, joined to
[`TblProperty`](#property-setup) by `Property_Id`.

| Field | Type | Holds |
| --- | --- | --- |
| `Property_Id` | Number | which property; joins `TblProperty` |
| `Sold_Date` | Short Text(8) | `yyyyMMdd` |
| `Settlement_Date` | Short Text(8) | `yyyyMMdd`, blank until it settles |
| `Currency` | Short Text(3) | a code from [`TblCurrCode`](#reference-data) |
| `Sold_Price` | Decimal(22,2) | |
| `Conveyancing_Cost` | Decimal(22,2) | |
| `Sale_Agent_Cost` | Decimal(22,2) | shown as **Sale Agent Cost** |
| `Settlement_Cost` | Decimal(22,2) | |
| `Other_Cost` | Decimal(22,2) | |

Nine columns in the list: the property's **Name** read across from `TblProperty`, the **Sold
Date** and **Settlement Date** as `dd-MMM-yyyy`, the **Currency**, then each amount with a `$` and thousands grouped to two places. The
entry area is the same shape as the purchase page's — a **Property Id** dropdown with the
property's name beside it, the Daily Input date picker with its `..` calendar, and money boxes on
the shared numeric filter. Add refuses a property that already has a sale, Update refuses to move
one onto a property that does, Delete asks first, and a sale whose property has since been deleted
shows as `(id)` and cannot be updated — all for the reasons set out under
[Property Purchase](#property-purchase).

**Whether a property is sold is this table, and only this table.** `TblProperty` used to carry
`Is_Sold` and `Sold_Date` as well, which meant the same fact in two places with nothing keeping
them in step — those three columns have been dropped, along with `Purchase_Date`. A property is
sold if it has a row here, and the date it sold is the one in that row.

---

### Property Purchase

`Process` ▸ Property ▸ Property Purchase records what a property cost to buy, in
`TblPropertyPurchase` — **one row per property**, joined to [`TblProperty`](#property-setup) by
`Property_Id`.

| Field | Type | Holds |
| --- | --- | --- |
| `Property_Id` | Number | which property; joins `TblProperty` |
| `Purchase_Date` | Short Text(8) | `yyyyMMdd` |
| `Settlement_Date` | Short Text(8) | `yyyyMMdd`, blank until it settles |
| `Currency` | Short Text(3) | a code from [`TblCurrCode`](#reference-data) |
| `Purchase_Price` | Decimal(22,2) | |
| `Stamp_Duty` | Decimal(22,2) | |
| `Conveyancing_Cost` | Decimal(22,2) | |
| `Building_Pest_Inspection_Cost` | Decimal(22,2) | shown as **B&P Inspection Cost** |
| `Buyers_Agent_Cost` | Decimal(22,2) | shown as **BA Cost** |
| `Settlement_Cost` | Decimal(22,2) | |
| `Other_Cost` | Decimal(22,2) | |
| `Down_Payment` | Decimal(22,2) | shown as **DP** |
| `Initial_Loan` | Decimal(22,2) | |
| `Percentage_Ownership` | Decimal(22,2) | the share of the property owned, 0 to 100 |

Every cost is **`DECIMAL(22,2)` created through ACE DDL**, not DAO `CreateField`, which silently
produces a BigInt and would round each of them to whole dollars — the same reason the other
money tables are built that way.

`Settlement_Date` sits **after** `Purchase_Date` rather than at the end, which took both tools:
ACE `ALTER TABLE ADD COLUMN` can only append, and only DAO can move a field afterwards, through
`OrdinalPosition`. It is set across **every** field rather than just the new one, so the order is
stated outright instead of depending on what the moved field displaces. Both harnesses read the
column order back from the database, so a move that silently failed would fail a check rather
than pass unnoticed.

`Currency` was added after the fact, and sits **before** the price rather than at the end for
the same reason `Settlement_Date` does, and it took the same two tools: Jet/ACE `ALTER TABLE
ADD COLUMN` can only append, and only DAO can move a field afterwards through
`OrdinalPosition`, which is again set across **every** field so the order is stated outright
rather than left to depend on what the moved field displaces. Existing rows were stamped
`AUD`, and the migration reads the column order back out afterwards, so a move that silently
failed fails the run rather than passing unnoticed.

In the entry area it is a **dropdown of `TblCurrCode`**, sitting between Settlement Date and
the price. The shared `Mdl1.Fill_Curr` opens every currency list on `IDR`; these two pages
then set `AUD`, since a property here carries an Australian `State` and `Post_Code`.
`CmbCurrency` is a `DropDownList`, so that assignment quietly does nothing when no `AUD` row
exists, which is the wanted behaviour rather than a failure.

> **The column is stored and shown, but it does not yet drive the formatting.** Both pages,
> and [Property Summary](#property-summary), still put a `$` on every amount unconditionally,
> the way they did when a property could only be in dollars. A property recorded in a
> non-dollar currency will therefore read with a `$` against it until those pages are taught
> to switch on `Currency` the way the multi-currency pages already do.

#### The list

Fourteen columns: the property's **Name** read across from `TblProperty`, the **Purchase Date**
and **Settlement Date** as `dd-MMM-yyyy`, the **Currency**, then every cost with a `$` and thousands grouped, to two places — the shared
`Mdl1.FormatAmt` already does exactly that — and last **Percentage Ownership (%)**, which is a
share rather than an amount and so reads `62.50 %` instead of carrying a dollar sign. A purchase whose property has since been deleted
still appears, showing `(id)` where the name would be, rather than vanishing from view.

#### The entry area

**Property Id** is a dropdown of the ids in `TblProperty`, with **the property's name shown
beside it** so an id never has to be recognised on its own. The date uses the same three
dropdowns and `..` calendar as Daily Input, bounded to the years the dropdown carries. Every
figure box carries the shared numeric filter, so only digits and a decimal point get in.

**Settlement Date** is the same picker again — three dropdowns and a `..` — sharing the one
calendar with the purchase date, which remembers which of the two opened it. It may be left
**empty**, since a purchase can be agreed before it settles; but a date with only some of its
parts filled in is refused rather than stored as whatever those parts run together into, and a
settlement **earlier than the purchase** is refused too. Property Sale has the same pair, and
behaves the same way.

**Percentage Ownership** is checked against **0 to 100** before anything is written — a share
outside that is not a share. The filter already keeps a minus sign out of the box, so in practice
it is the upper end that does the work, but both ends are checked rather than one being relied on
from somewhere else.

**Stamp Duty has a box of its own.** It is a field on the table and a column in the list, but was
missing from the inputs as originally specified — which would have left that column permanently
at zero with no way to fill it.

**One record per property** is enforced by the page rather than by a key on the table: Add refuses
a property that already has a purchase and says to use Update instead, and Update refuses to move
a record onto a property that already has one. Delete asks first.

If the property behind the selected row has been deleted, the page **says so in red and refuses
to update it**. That case is worth guarding explicitly: `CmbPropertyId` is a `DropDownList`, and
assigning an id that is not among its items does nothing at all, silently — so without the check
the box would sit showing the previous record while the rest of the form showed this one.

---

### Property Setup

`Process` ▸ Property ▸ Property Setup maintains `TblProperty`: one row per property.

| Field | Type | Holds |
| --- | --- | --- |
| `Property_Id` | Number, **primary key** | handed out by the page — see below |
| `Name` | Short Text(50) | what the property is called |
| `Address` | Short Text(150) | street address |
| `Suburb` | Short Text(50) | |
| `State` | Short Text(3) | a code from [`TblState`](#state-setup) |
| `Post_Code` | Short Text(4) | digits only |

It holds **what a property is, and nothing about what happened to it.** It used to carry
`Purchase_Date`, `Is_Sold` and `Sold_Date` too; those have been dropped, and now live on
[`TblPropertyPurchase`](#property-purchase) and [`TblPropertySale`](#property-sale) beside the
costs that belong with them. Keeping them here as well meant the same fact written twice with
nothing holding the two copies together.

`Name`, `Address` and `State` are all reserved words in Access, so **every** column is bracketed
rather than only the ones that have to be.

**`Property_Id` is a plain Number with a primary key on it, not an AutoNumber**, so the page hands
out the next one itself: `Max([Property_Id]) + 1`, not a row count, which would hand out an id
again after a deletion. The primary key is what makes a repeat impossible rather than merely
unlikely.

#### The list

A row per property, in id order:

| Column | What it holds |
| --- | --- |
| `Property Id` | `Property_Id` |
| `Name` | `Name` |
| `Full Address` | `Address`, `Suburb`, `State` and `Post_Code` run together with spaces |

Clicking a row loads it back into the entry area — read from the table rather than off the grid,
since the address is one column there and cannot be taken apart again.

#### The entry area

**Property Id** appears only once a record has been picked: it is the table's own number, not
something anyone types, so there is nothing to show until there is a record it belongs to.

Six inputs, one column. **State** is a dropdown filled from `TblState`, so the codes cannot
drift from the list [State Setup](#state-setup) maintains. There are no dates here any more, and
so no date pickers and no calendar — [Property Purchase](#property-purchase) and
[Property Sale](#property-sale) each carry their own.

Refused before anything is written: an empty name, and a post code that is not digits.

**Add** hands out the next id and inserts. **Update** works on the row picked from the list and
never changes the id — it is the key the row is found by, and what the purchase and sale records
point at; both refuse before a row has been picked. **Clear** empties the entry area and drops the
selection, so Add starts from nothing.

**Delete refuses while a purchase or sale record still belongs to the property**, and says how
many, rather than leaving those rows pointing at something that is gone. With none, it asks first,
naming the property.

---

### Interval Setup

`Administration` ▸ Interval Setup maintains `TblInterval`: how often a distribution or dividend
is paid, one row per interval.

| Field | Type | Holds |
| --- | --- | --- |
| `Name` | Short Text(20) | what the interval is called |

It ships with `Monthly`, `Quarterly`, `Half Yearly` and `Yearly`.

The page is [Property Rental Expense Type Setup](#property-rental-expense-type-setup) exactly:
a read-only grid, one `Name` box, a count underneath, and **Add** / **Update** / **Delete** /
**Back**. `Name` is the only field, so it is also what identifies a row — the page holds on to
the name a row had when it was picked, since a rename would otherwise be indistinguishable from
a new interval. Add refuses a name already on file, Update refuses a rename onto one, and
Delete asks first.

**It sits directly under `Administration`, not in a submenu** — beside Financial Year Setup
rather than inside the ETF/Stock group. Intervals are not an ETF/stock idea in themselves;
`TblETFStocks` is simply the first table to name one.

> `TblETFStocks.Distribution_Dividend_Interval` stores the **name**, not a key, so a rename
> here does not follow it — the ticker is left naming an interval that no longer exists, and
> its dropdown comes up blank. The same holds for a delete. That is the guarding
> [Super Fund Setup](#super) already does and this page does not, and it is what will need
> adding the day anything calculates from the interval rather than just displaying it.

---

### Property Rental Expense Type Setup

`Administration` > Property > Property Rental Expense Type Setup maintains
`TblPropertyRentalExpenseType`: the kinds of expense a rental property can carry, one row
per kind.

| Field | Type | Holds |
| --- | --- | --- |
| `Name` | Short Text(50) | what the kind of expense is called |

It ships with five: `Landlord Insurance`, `Council Rate`, `Water Rate`,
`Tax Depreciation Report` and `Family Loan Interest`.

**`Name` is the only field, so it is also what identifies a row.** There is no code and no
id beside it, which is why the page holds on to the name a row had when it was picked: a
rename would otherwise be indistinguishable from a new type, and Update would have nothing
to match the old row on. Add refuses a name already on file, Update refuses a rename onto
one, and Delete asks first. `Name` is a reserved word in Access, so it is bracketed
wherever it appears, as on [State Setup](#state-setup).

> Nothing joins to this table yet, so a rename carries no dependent rows with it and a
> delete leaves nothing pointing at a type that has gone. Both will need guarding the day
> an expense record refers to a type by name - the way [Super Fund Setup](#super) already
> has to push a rename into `TblSuper`.

> Adding this page changed the shape of one **other** form. State Setup was the Property
> submenu's only member, so every form omitting itself left that submenu out entirely -
> `Setup_State` therefore had no Property menu at all. With a second member it grows one
> back, holding just this page.

---

### Tax Allocation Setup

`Administration` ▸ Tax ▸ Tax Allocation Setup maintains `TblTaxAllocation`: a tax rate and
the share of interest taxed at it, one row per rate.

| Field | Type | Holds |
| --- | --- | --- |
| `Tax_Rate` | Decimal(22,2) | the rate, as a percentage |
| `Allocation` | Decimal(22,2) | the share of the interest taxed at it, as a percentage |

It ships empty. This is where the bands the two tax calculators work from are kept —
[Tax deductable interest](#the-tax-deductable-interest-calculator) and
[Before tax interest](#the-before-tax-interest-calculator) both **load this table when they
open**, and neither writes to it. A rate changed here shows on both the next time either is
opened; edits made on a calculator go nowhere near it.

#### The rate identifies the row

There is no id beside the two figures, so `Tax_Rate` is what identifies a row — and two rows
at the same rate would only ever be one row at the sum of their allocations. The page holds
on to the rate a row was picked under, so a changed rate *moves* that row rather than leaving
the old one behind, which is the difference between **Update** and **Add**: one insists the
rate is new, the other insists a row has been picked from the grid.

**Both figures go into the statement as bare numbers, not quoted text**, written from the
parsed value with an invariant format. A machine set to a comma decimal separator would
otherwise send `32,50` and Access would read two arguments where one was meant.

#### Up to a hundred, and the total says so

The rows divide up one lot of interest, so **their allocations cannot come to more than
100 %**. An Add or Update that would push the total past it is refused, and the message says
how much is left to allocate. The check ignores the row being changed, which is what lets a
row be enlarged: without it, taking a 15 % row to 20 % would be measured against a total that
already counted its own 15 %.

That is the same rule both calculators apply to the bands typed into them, and the same one
[ETF/Stock Diversification Allocation](#allocation) applies to its own allocations.

A **Total Allocation** under the entry area says where it stands: green at 100 %, and red
with *n % still to allocate* below it. Short of a hundred is allowed — it just means the
table is not finished.

> **The page carries no Tax entry of its own.** Tax Allocation Setup is the only page in the
> group, and a page never lists itself, so the group would be an empty dead end — the entry
> appears on every *other* Administration page's menu, and on `Main_Form`. Adding a second
> Tax page means giving this one the group back, with that page in it. State Setup was in
> exactly this position until Property Rental Expense Type Setup joined it.

> Adding it was what finally tipped [the menu bar](#the-menu-bar-and-why-it-is-one-entry-wide)
> into being fixed: the Tax group landed nowhere on fourteen of the twenty forms that carry
> the Administration menu. Those bars now hold a single `Administration` entry instead.

---

### State Setup

`Administration` ▸ Property ▸ State Setup maintains `TblState`: a state code and the full name it
stands for.

| Field | Type | Holds |
| --- | --- | --- |
| `Name` | Short Text(3) | the state code, e.g. `NSW` |
| `Long_Name` | Short Text(50) | the full name, e.g. `New South Wales` |

`Name` is a reserved word in Access, so it is bracketed as `[Name]` in every statement that
touches it — the same treatment `TblSuper` and `TblFinancialYear` need for their own `Name`.

The table ships with the six states and two mainland territories:

| Code | Name | | Code | Name |
| --- | --- | --- | --- | --- |
| `ACT` | Australian Capital Territory | | `SA` | South Australia |
| `NSW` | New South Wales | | `TAS` | Tasmania |
| `NT` | Northern Territory | | `VIC` | Victoria |
| `QLD` | Queensland | | `WA` | Western Australia |

These are the official Australia Post abbreviations, which is what a state code means here. **Three
characters is the widest of them, not a fixed width** — `NT`, `SA` and `WA` are two, and they are
stored as they are actually written rather than padded out to fill the field.

The page itself is the standard setup shape, laid out on `Setup_Curr`'s geometry to the pixel: the
rows in a read-only grid in code order, a box for each field, and **Add** / **Update** / **Delete** /
**Back** across the bottom on `Setup_Super_Fund`'s measurements — 85x28 at a 95px pitch.

**Clicking a row copies it into the boxes**, ready to change or delete — the selection-fills-the-
entry-area behaviour that `Setup_Super_Fund`, `Setup_Financial_Year` and the other newer setup
pages have. Without it the page could only ever insert, since there would be no way to bring an
existing row back without retyping its code exactly. `Get_Data` guards itself with a `Filling`
flag while it refills the grid: adding rows moves the current row, and the handler would otherwise
type the first state over whatever the boxes held. (`Setup_Curr`, `Setup_Curr_Rate` and the three
oldest account pages still lack the handler entirely.)

#### Add against Update

The two buttons are what `Setup_Super_Fund` has, and they divide the work the same way — one
insists the code is **new**, the other insists a row has been **picked**:

| | Add | Update |
| --- | --- | --- |
| Needs a row picked from the grid | no | **yes** — otherwise *Please select a state from the list first* |
| Code already in the table | refused, *State Code already exists* | allowed only if it is the picked row's own code |
| Changing the code | n/a | **renames that row**, carrying the name with it |
| Empty code | refused | refused |
| Nothing actually changed | n/a | refused, *Nothing has been changed* |

The page remembers the code the row was picked under in `OrgCode`, and Update writes
`where [Name] = OrgCode`. That is what lets a code be *changed*: without it a retyped code would be
indistinguishable from a new one, which is exactly the ambiguity the single Setup button had — it
inserted or updated depending on whether the typed code happened to exist, so a typo silently
created a row instead of being refused. `OrgCode` is cleared whenever the grid is refilled, so
Update always refuses until a row has been picked afresh.

Nothing joins to `TblState` yet, so neither button has dependent rows to carry along or guard
— unlike `Setup_Super_Fund`, where a rename has to be pushed into `TblSuper` and a delete is
blocked while any super record still names the fund.

**The page carries no Property entry of its own.** State Setup is the only page in the group, and a
page never lists itself, so the group would be an empty dead end — the entry appears on every
*other* Administration page's menu, and on `Main_Form`. Adding a second Property page means giving
this one the group back, with that page in it.

---

### Currency Rate Setup

`Administration` ▸ Currency ▸ Currency Rate Setup maintains `TblCurrRate`: one rate per
currency per day. A currency and a date pick the row, the list beside them shows every rate
that currency has ever had newest first, and **Setup** writes what is in the Rate box against
the date on screen — inserting or updating, since a currency and a date name at most one row.

#### Get Latest Currency

The first of the two buttons before **Setup** fetches today's rate for **the currency on
screen** and saves it, in one press. That is what sets it apart from
[Get Dividend Yield from Yahoo Finance](#get-dividend-yield-from-yahoo-finance), which fills a
box and stops: a yield is a starting point to be adjusted before it is stored, while a rate is
a fact about a day and there is nothing to look over before writing it down.

**It saves against today, whatever date the page was showing.** A rate read just now is not a
fact about some other day, so the date pickers are moved to today with it and the list is
redrawn — the page ends up showing the row that was written rather than the one that was on
screen before the press.

Yahoo quotes a currency pair as though it were an instrument, so the rate comes from the same
chart endpoint the other two network calls use:

```
https://query1.finance.yahoo.com/v8/finance/chart/{ISO}IDR=X?interval=1d&range=5d
```

`AUDIDR=X` is the price of one Australian dollar in rupiah, which is exactly what
[`Curr_Rate` holds](#multi-currency-handling) — so the figure needs no arithmetic doing to it,
only rounding to the two decimal places the column keeps. `regularMarketTime` comes back with
it and is quoted in the confirmation, so a stale weekend quote is visible as one.

> **Two of the currency codes are the user's own rather than ISO 4217.** `BHT` is the Thai baht
> and `YEN` the Japanese yen, and Yahoo has never heard of either — `BHTIDR=X` is a 404. They
> are mapped to `THB` and `JPY` on the way out and nowhere else, so the codes in `TblCurrCode`
> are left exactly as they are. Anything not on that list goes out as it stands, so a currency
> added later under a proper code needs nothing doing here.

**`IDR` never reaches the network.** It is the base every other rate is measured in, so its own
rate is 1 by definition — there is no pair to ask for, and `IDRIDR=X` is a 404 like the other
two. The button says so and saves the 1 anyway, which keeps the base on the same footing as
every other currency rather than a special case the user has to remember.

Two things are refused rather than guessed at. A currency Yahoo does not quote is named in the
error along with the pair that was asked for, and **nothing is written** — a missing rate leaves
`Mdl1.GetCurrRate` falling back, which is recoverable, where a wrong one is not. And a rate that
**rounds to nothing** at two decimal places is refused for the same reason: a zero written there
would be multiplied through every conversion in the application.

While the button is working, it and **Setup** and **Back** are all disabled and the cursor is a
wait cursor. The call runs on the UI thread, so the form is frozen regardless — the disabling is
what stops a queued click landing after it.

#### Get All Latest Currency

The button beside it does the same thing once per row in `TblCurrCode`, which is rather the
point: rates are only worth much as a set, and six dropdown selections to collect one
consistent day of them is six chances to forget the sixth.

**The whole run shares one date**, read before the first fetch rather than per currency, so a
pass that straddles midnight cannot land half its rates on one day and half on the next.

A currency that cannot be fetched is **collected rather than thrown**: one Yahoo has stopped
quoting does not cost the others their update. The summary counts what was saved and lists
what was not, with the reason against each:

```
5 of 6 currency rate(s) saved against 28 September 2026.

Not updated :

ZZZ : Yahoo Finance does not quote ZZZIDR=X, so there is no rate to fetch for ZZZ.
```

It comes up as a **Success** when everything landed and as an **Error Message** when anything
did not — the same shape **Get Latest Price** uses on the price page, for the same
reason: a partial result is not a failure, but it is not something to dismiss unread either.

It moves the date pickers to today and redraws the list exactly as the single-currency button
does, so the page ends up showing the row it just wrote for whichever currency is selected.
Pressing either button twice in a day updates rather than duplicating, because a currency and
a date name at most one row.

> Fitting four buttons across 574px is what finally made the tab order read left to right.
> **Back** had a lower `TabIndex` than **Setup** and was being reached first; with a third and
> fourth button on the row that was no longer something to leave alone.

#### One place a rate is written

All three buttons go through the same `Save_Rate`, so a rate saved in bulk is
indistinguishable from one saved on its own or typed by hand. Sharing it also fixed
something that was already there: the rate used to be pasted into the statement as whatever
was in the box, which on a machine whose decimal separator is a comma would send
`12617,80` to Access as **two arguments rather than one rate**. It is now formatted
invariantly, the way every other number this application writes as a bare SQL literal is.

> The page title was reading **CURRENCY RATE** rather than *CURRENCY RATE SETUP*: the label was
> 292px wide and the text needs 399. It had also been overlapping the Currency dropdown by a
> pixel. Both were there before this button was, and both are fixed — the label is now 430px
> and sits four pixels clear of the row below it.

---

### ETF/Stock Setup

`Administration` ▸ ETF/Stock ▸ ETF/Stock Setup maintains `TblETFStocks`. The entry area takes
eight fields, of which one is never typed:

| Field | Control | Holds |
| --- | --- | --- |
| Ticker | text | the ticker as the exchange writes it |
| Exchange Suffix | dropdown from `TblETFStocksExchangeSuffix` | `AX`, or `None` |
| Full Ticker | read-only | derived from the two above |
| Distribution/Dividend Yield | text, digits and a point | a percentage, 2 dp |
| Distribution/Dividend Interval | dropdown, blank plus `TblInterval` | how often it pays |
| Expense Ratio | text, digits and a point | a percentage, 2 dp |
| Look-Through Ticker | text, upper-cased as typed, optional | another ticker whose holdings stand in for this one — see below |

The grid shows it as a **Look-Through** column after **Expense Ratio**.

#### Look-Through Ticker

Leave it blank for almost everything. It exists for a fund that
[Investment plan top holdings](#investment-plan-top-holdings) cannot look through by itself because
Yahoo Finance publishes no holdings for it, but which invests through another fund that Yahoo does
cover. Typing that fund's ticker here makes the page use **its** holdings, at this ticker's
allocation:

| Full Ticker | Look-Through Ticker | Why |
| --- | --- | --- |
| `JPEQ.AX` | `JEPQ` | JPEQ.AX is the ASX listing of JPMorgan's Nasdaq Equity Premium Income strategy and invests in the US fund JEPQ. Yahoo lists JEPQ's top holdings but none for JPEQ.AX. |

It is the **Yahoo** ticker, written as Yahoo writes it: `JEPQ`, or `VAS.AX` for an ASX fund. It is
not checked against `TblETFStocks`, since the fund it names is usually not one you hold. Nothing
else in the application reads it: prices, yields, expense ratios and every other page still treat
the ticker as itself.

A fund with no such twin, such as **`VVLU.AX`** (Vanguard Global Value Equity Active), stays
blank. Being a Vanguard fund, it needs nothing set: the top holdings page reads its holdings from
Vanguard's own site when Yahoo has none (see
[Vanguard, when Yahoo has nothing](#vanguard-when-yahoo-has-nothing)). Set a Look-Through Ticker
only for a fund that neither Yahoo nor Vanguard covers but that invests through one Yahoo does.

#### The In Yahoo Finance flag, and why it is gone

`TblETFStocks` carried a Yes/No `In_YahooFinance` alongside those, shown as a `Y`/`N`
dropdown here and as a column in the grid. **It no longer exists**: it was dropped from the
table, and nothing reads, writes or shows it.

It meant *Yahoo carries this ticker*, and three things used to turn on it:

| What asked | Then | Now |
| --- | --- | --- |
| [ETF/Stock Price](#etfstock-price-rules), both buttons | only flagged tickers could be priced | **the ASX prices its own listings**, so any ticker can be |
| [Get All Dividend Yield](#get-all-dividend-yield-from-yahoo-finance) | only flagged tickers were asked | every ticker is asked; one Yahoo will not answer for is reported |
| [Get All Expense Ratio](#get-all-expense-ratio) | the suffix sent ASX holdings to the exchange, the flag let the rest through to Yahoo, and a ticker with neither was dropped | the suffix decides it alone, and nothing is dropped |

Once prices stopped depending on it, what was left was a flag that could only **narrow** two
runs, and narrowing them bought nothing: a ticker Yahoo does not carry costs one request to
discover, and being told so is better than being quietly left out. So the field went.

> **Dropping it is a schema change**, applied with
> `ALTER TABLE TblETFStocks DROP COLUMN In_YahooFinance` against the live database, the
> sample under `Sample Database/`, and the two copies under `bin/`. **An older build will
> not run against a migrated database**: every page that still names the column in a
> `SELECT` fails at the first read. Keep the two together.

**The yield and the interval may both be left empty.** A ticker that pays nothing has a yield
of `0.00` and a blank interval, which is what the blank first entry in the dropdown is for —
the list is `CmbInterval.Items.Add("")` followed by `TblInterval` in name order, so blank is
always reachable and is what a new ticker starts on. The yield and expense ratio boxes take
digits and a decimal point only, through `Mdl1.NumericKeyPress`: neither figure can be
negative, so no minus sign is let through. Anything unparseable reads as `0`.

Both are rounded to two places and shown back with a per-cent sign — `4.25 %` in the grid,
`4.25` in the box, since the box is what may be typed over. **Each is a percentage figure, not
a fraction**: a yield of `4.25` means 4.25 %, and an expense ratio of `0.04` means 0.04 % — not
4 %. Nothing in the table divides either by a hundred; the forecast pages that use the yield
do that themselves.

#### Get Dividend Yield from Yahoo Finance

The first of the two buttons on the Yahoo row fills the yield box from Yahoo Finance.
**It fills the box and stops there** — nothing is written until Setup is pressed, so the
figure can be overtyped like any other. Yahoo's number is a starting point, not the last word.

It is refused only if the ticker does not resolve. There is nothing else to check: a ticker
Yahoo does not carry comes back as one it could not answer for, which costs a request and
says more than a refusal made in advance would have.

**Yahoo has no free endpoint that simply states a yield.** The `quote` and `quoteSummary`
endpoints that used to carry one now answer `401` without a crumb. The chart endpoint the
price page already uses still answers plainly, and asked for dividend events it returns
everything the figure is made of — so the yield is **worked out here rather than read off**:

```
https://query1.finance.yahoo.com/v8/finance/chart/{Full_Ticker}?interval=1d&range=1y&events=div
  regularMarketPrice        ->  the price to measure against
  currency                  ->  what that price is quoted in (display only)
  events.dividends[].amount ->  summed over the trailing 12 months

  yield = (sum of dividends / price) x 100,  rounded to 2 dp
```

That is a **trailing twelve month** yield over the current price, which is what Yahoo's own
figure means. Each dividend event is an `amount` against the `date` it went ex; the pair is
unique to those events — a split carries a ratio, not an amount — so they are read straight
out of the payload with a regular expression, the same way the price page avoids taking a
JSON dependency. Events older than a year are dropped even though `range=1y` should not
return any.

The dialog afterwards says what the figure was made of — how many distributions, what they
totalled, and against what price — so an unexpected number can be judged rather than just
accepted:

> 4 distribution(s) totalling AUD 4.8499 in the last 12 months against a price of AUD 147.00
> gives A200.AX a yield of 3.30 %. Change it if you need to, then press Setup to save it.

**A ticker that paid nothing is an answer, not a failure.** It sets `0.00` and says so,
rather than reporting an error — plenty of holdings pay no distribution at all. A genuine
failure is different: an unknown ticker returns HTTP 404 and is named as such, a network
problem reports the underlying error, and in both cases **the yield box is left exactly as
it was**.

Like the price page's sync, the call runs on the UI thread and the form freezes for its
duration — one request, so briefly. The button disables while it runs and comes back in a
`finally`, so a failure cannot leave it dead.

#### Get All Dividend Yield from Yahoo Finance

The button beside it does the same fetch for **every ticker that is set up**, and
**saves each one as it comes back**. That is the one way the two differ: a single figure can
be looked at before it is taken, so the first button leaves it in the box for you; a whole
list cannot, so the second writes `Distribution_Dividend_Yield` straight to `TblETFStocks`.
It is the same bargain [Get All Latest Currency](#get-all-latest-currency) makes one page over.

```
select Full_Ticker from TblETFStocks order by Full_Ticker
```

**Nothing narrows the selection.** The list used to be drawn `where In_YahooFinance = True`,
and a ticker without the flag was never asked about; with the flag gone from the table every
ticker is asked, and one Yahoo does not carry is **reported as a failure rather than left
silently out** — the more honest of the two, at the cost of one request to find out. Nothing
on screen narrows it either: the row selected in the grid and the ticker in the entry boxes
make no difference to which tickers are fetched.

**The list is read and the reader closed before anything is fetched or written.** Jet will not
carry a second command on a connection while a reader is open on it, and the updates go down
the same `Mdl1.conn` as the read — so the whole list is collected first and the loop runs
against that.

**One ticker Yahoo will not answer for stops that ticker, not the run.** Each failure is kept
with its reason and the loop moves on, so one bad symbol cannot cost you the other forty. The
dialog afterwards counts what was saved against what was asked for, and lists the rest:

> 2 of 3 dividend yield(s) updated from Yahoo Finance.
>
> Not updated :
>
> ZZNOSUCH.AX : Yahoo Finance does not recognise the ticker ZZNOSUCH.AX.

A run with nothing left out comes up as a **Success** in one line; a run that left anything
out comes up as an **Error Message** carrying the list, for the same reason
[Get All Latest Currency](#get-all-latest-currency) does — a partial result is not a failure,
but it is not something to dismiss unread either.

**A ticker that paid nothing is saved as `0.00`, not skipped.** Saving it is the point: a
holding that has stopped paying leaves a yield on record that has stopped being true, and only
writing the zero clears it.

Afterwards the grid is redrawn, and **if the entry boxes are showing one of the tickers that
just changed, the yield box is moved to the new figure with it**. Otherwise the next press of
**Setup** would write the box's stale figure straight back over what was just fetched.

**Every button on the page is disabled for the length of a run**, not just the one pressed.
A **Setup** in the middle of one would do exactly that overwrite, and **Back** would leave the
rest of the run talking to a closed form. They come back in a `finally`, so a failure cannot
leave the page dead — and the single-ticker button now locks the page the same way, where it
used to disable only itself.

> Fitting the second button in put the two Yahoo buttons on a row of their own, with
> **Setup**, **Delete** and **Back** on a row beneath, and grew the form from 482px to 516px
> to hold it. The two fetch buttons sit together because that is where the eye looks for the
> pair — the arrangement [Currency Rate Setup](#get-all-latest-currency) already uses.

#### Get All Expense Ratio

The button at the left of the **Setup** row fetches the expense ratio of **every ticker it has
somewhere to ask about**, and **saves each one as it comes back** — the bargain
[Get All Dividend Yield](#get-all-dividend-yield-from-yahoo-finance) makes, for the same reason:
a whole list cannot be looked over first. There is no single-ticker version; the box can be
typed into and saved with **Setup** like any other figure.

**Where a ticker is asked depends on where it trades**, because no one source has them all:

| Ticker | Asked of | Endpoint | Read from |
| --- | --- | --- | --- |
| `Exchange_Suffix` is `AX` | the ASX | `https://asx.api.markitdigital.com/asx-research/1.0/etfs/{Ticker}/key-statistics` | `fundamentals.managementFeePercent` — already a percentage |
| anything else | Yahoo Finance | `https://query1.finance.yahoo.com/v10/finance/quoteSummary/{Full_Ticker}?modules=quoteType,fundProfile&crumb={crumb}` | `fundProfile.feesExpensesInvestment.annualReportExpenseRatio.raw` — a fraction, so × 100 |

**Yahoo will not do for an ASX fund.** It knows them, but leaves the expense ratio empty for
every one — all eleven ASX tickers in the database came back blank, while SCHD came back
`0.06 %`. Worse, it calls two of them, JPEQ.AX and VVLU.AX — both active ETFs — `EQUITY`,
which would have had them saved as shares at `0.00`. The research API behind asx.com.au has
them all, listed investment companies included (AFI and ARG are `0.14 %`), and it is asked by
the bare code — `A200`, not `A200.AX`. **The suffix decides it on its own.** It used to take
the suffix *and* an `In_YahooFinance` flag — the suffix to send an ASX holding to the
exchange, the flag to let anything else through to Yahoo — and a ticker with neither was
dropped from the run. With the flag gone from the table there is nothing to drop: an ASX
holding goes to the exchange and everything else to Yahoo.

**A share is saved as `0.00`, not reported.** It is not a fund and charges nothing for holding
it, so `0.00` is the answer, the same way a ticker that paid nothing has a yield of `0.00`.
Each source has its own way of saying so:

- **Yahoo** gives a `quoteType` of `EQUITY` for a share — GOOGL — and `ETF` for a fund. It is
  only trusted with this off the ASX, for the reason above.
- **The ASX** gives no fee and **no net asset value** for a company — BHP, CBA, and the CDIs
  and stapled securities as well. Every fund it lists carries a NAV, so a fund that comes back
  without a fee is a figure the ASX does not have, and **is reported rather than zeroed**:
  `0.00` against a fund would look like a real figure and be wrong. The API also writes
  `-32768` for any figure it does not have, so a negative fee is read as no fee.

**`quoteSummary` wants a crumb.** It answers `401` to a bare request; the crumb comes from
`/v1/test/getcrumb`, which only hands one to a caller holding the cookie `fc.yahoo.com` sets —
and that page sets it on a `404`, so its failing is expected. `WebClient` keeps no cookies, so
these requests go through `HttpWebRequest` with a `CookieContainer` (`Download`) instead. The
crumb is asked for **once per run, by the first ticker that needs it**: a run of nothing but
ASX tickers never contacts Yahoo, and if no crumb can be had, each Yahoo ticker in that run is
listed with the reason while the ASX ones carry on.

**The same field turns up twice in Yahoo's answer**: once for the fund, and again under
`feesExpensesInvestmentCat` as the average for its category — `0.85 %` against SCHD's own
`0.06 %`. Only the fund's own block is searched, so a fund Yahoo has no figure for is reported
as such rather than quietly handed its category's.

**One ticker that cannot be answered for stops that ticker, not the run**, and whatever is
already on record for it is left alone. The dialog counts what was saved against what was
asked about and lists the rest:

> 14 of 15 expense ratio(s) updated.
>
> Not updated :
>
> ZZNOSUCH.AX : The ASX does not recognise the code ZZNOSUCH.

An unknown ASX code comes back as `400 Symbol not found` rather than a `404`, and is named as
such; an unknown Yahoo ticker is the `404` the yield button already reports. A clean run is a
**Success**, and one that left anything out is an **Error Message** carrying the list, as on
every other bulk button.

Afterwards the grid is redrawn, and the expense ratio box is moved to the new figure if it is
showing one of the tickers that changed — otherwise the next **Setup** would write the old
figure back over it. Every button on the page is disabled for the run and comes back in a
`finally`, the same lock the two yield buttons take. A run is one request per ticker, plus two
for the crumb if anything is asked of Yahoo — under a second a ticker when it was tried.

> The Expense Ratio row went in under the interval, which moved both button rows down 26px
> and grew the form from 516px to 542px. The button took the empty slot at the left of the
> **Setup** row, directly under **Get Dividend Yield from Yahoo Finance** and the same width.
> In tab order the box comes straight after the interval and the button straight after the
> two yield buttons; the labels and the menu strip were renumbered to make room, and none of
> them takes focus.

#### The rest of the page

`Full_Ticker` is the key, so the single **Setup** button is an upsert on it — see
[Reference data](#reference-data) for how it is derived. The grid lists the yield and interval
as **Yield** and **Interval** rather than repeating the full captions, and the entry labels
below spell them out. At 557px the headings still wrap onto two lines, which the header row —
sized to fit — does on its own. The fill weights are set so **no figure is cut short**: the
widest is a yield in double figures — JPEQ's `10.57 %`. **Dropping In Yahoo Finance gave the
other six columns its 16 points of weight back**, so the grid is roomier than it was with
seven.

---

#### The menu bar, and why it is one entry wide

**Every Setup form's bar carries exactly one entry, `Administration`, with the whole menu
nested under it** — the shape `Main_Form` has always had. It is worth knowing why, because
the obvious alternative does not work.

A Form's main `MenuStrip` **does not overflow**. Whatever does not fit the bar is silently
dropped: no chevron, no error, the entry simply lands nowhere and is unreachable. Setting
`CanOverflow` changes nothing — it is a `ToolStrip` property that a main menu ignores.

The Setup forms used to lay the whole Administration menu flat across the bar, seven to ten
entries wide, and **eighteen of the nineteen were losing entries** — between one and six
each. It was never only the 616px pages: 574, 576, 640, 700 and even the 840px Super page
lost something, because what fits depends on the running width of the captions rather than
on any round number. A page omits its own entry, which shortens its bar by exactly that much,
so two bars of the same width lost different amounts.

Nesting was chosen over widening because **one item cannot overflow a bar**: the fix holds
however many Setup pages are added later, where widening would have to be revisited each
time — and it would have meant resizing eighteen forms whose layouts are otherwise settled.
Nothing moved on the forms: each strip kept its size and position, and every entry kept its
name, caption, order and handler. Only the level it sits at changed.

> Three forms were also missing entries outright, which no amount of room would have fixed.
> `Setup_Acct_Type_Ref` had no Property group and so never got the Tax group either;
> `Setup_Activa_Passiva` had no Financial Year Setup and so never got Interval Setup;
> `Setup_Financial_Year` had no Interval Setup. Each is the same mistake: **a script that
> adds a menu entry to every form anchors on a sibling entry, and a form omits its own** — so
> whichever form is the exception gets silently skipped, and the next script anchoring on the
> skipped entry skips it again. Anchor on something every form has.

Every Setup form now reaches all eighteen of the others, and no form with a menu clips
anything — measured by opening all thirty-seven of them and reading back each item's
`Placement`.

---

### Removed features

An earlier stock-portfolio feature (a `Setup_Stocks` form backed by `TblStocks`, `TblStocksMaster`
and `TblStocksTrn`) has been removed, along with the unused `TblHistPurchCurr` and
`TblNonCurrentAssetAcctRef` tables. Non-current assets are now flagged by the `Current_Asset`
boolean on `TblAcctRef` instead of a separate reference table.
