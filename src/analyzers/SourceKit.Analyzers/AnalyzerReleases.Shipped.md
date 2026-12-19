## Release 1.0

### New Rules

 Rule ID | Category    | Severity | Notes                                                                    
---------|-------------|----------|--------------------------------------------------------------------------
 SK1000  | Usage       | Error    | Checkes if type is partial when it supposed to be                        
 SK1100  | Design      | Error    | Properties cannot be private
 SK1101  | Design      | Error    | Fields cannot be public
 SK1102  | Design      | Error    | Each field must have a separate declaration
 SK1200  | Usage       | Error    | Null forgiving operator is not allowed                                   
 SK1201  | Usage       | Error    | #nullable disable is not allowed                                         
 SK1300  | Usage       | Error    | When using LINQ's OfType, the casted type must be derived from base type 
 SK1301  | Performance | Error    | Do not chain LINQ methods after collection materialization               
 SK1302  | Usage       | Error    | Keep the spread operator simple
 SK1400  | Design      | Error    | Use C# properties over fields + getter/setter                            
 SK1500  | Design      | Error    | Type argument for Dictionary's TKey must implement IEquatable            
 SK1501  | Design      | Warning  | Using ForEach method is not allowed
 SK1502  | Usage       | Error    | Use an empty list pattern for collection length checks
 SK1601  | Style       | Error    | Move trailing Boolean AND/OR and arithmetic operators (+, -, /, *) to continuation lines
 SK1602  | Style       | Error    | Use braces around loops and if statements with multiline conditions
 SK1603  | Style       | Error    | Keep consecutive property accesses on the same line as the initial identifier
 SK1604  | Style       | Error    | Place ToDictionaryAsync key selector, value selector, and cancellation token on separate lines

; SKSP2002 suppresses IDE0008 for [AllowsVarKeyword] types, method returns and task results.
