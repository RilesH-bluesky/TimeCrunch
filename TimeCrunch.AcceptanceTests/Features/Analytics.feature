@acceptance
Feature: Analytics
  A user sees how productive they have been (what is open, what is overdue, what they finished
  and whether they finished it on time) and can keep a copy of those numbers.

  Rule: The board summarises the user's own work (REQ019)

    @REQ019 @AT-23
    Scenario: A new user is told there is nothing to show yet
      Given Mia is signed in
      When Mia views her analytics
      Then Mia is told "No data available yet. Complete tasks to populate your analytics board"

    @REQ019 @AT-23
    Scenario: The board shows open, overdue and on-time work
      Given Mia is signed in
      And Mia has a task "Late report" due yesterday
      And Mia has a task "Next week" due in 7 days
      And Mia has a completed task "Done on time" due today
      When Mia views her analytics
      Then her analytics show:
        | measure                      | value |
        | Open tasks                   | 2     |
        | Overdue open tasks           | 1     |
        | Completed in the last 7 days | 1     |
        | On-time rate                 | 100%  |

  Rule: The board can be exported for the selected period (REQ020)

    @REQ020 @AT-24
    Scenario: Exporting the analytics
      Given Mia is signed in
      And Mia has a completed task "Done on time" due today
      When Mia exports her analytics for the last 30 days
      Then Mia is told "Export successful"
      And the exported file contains "Completed in period,1"
      And the exported file contains "Period,Last 30 days"
