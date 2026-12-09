@acceptance
Feature: Tags
  A user labels tasks with their own tags so they can group related work and focus on one
  group at a time.

  Rule: Tag names are unique for each user, whatever the letter case (REQ010)

    @REQ010 @AT-13
    Scenario: A tag name that already exists in another case is refused
      Given Mia is signed in
      And Mia has a task "Gym" tagged "Health"
      When Mia creates a tag "health" for "Gym"
      Then Mia is told "Tag Name Exists"
      And Mia has only the tag "Health"

  Rule: Tags can be added to and removed from a task; removing does not delete the tag (REQ011)

    @REQ011 @AT-14
    Scenario: Adding an existing tag to a task
      Given Mia is signed in
      And Mia has a task "Run" tagged "Health"
      And Mia has a task "Gym" due today
      When Mia tags "Gym" with "Health"
      Then "Gym" shows the tag "Health"

    @REQ011 @AT-14
    Scenario: Removing a tag from a task keeps the tag
      Given Mia is signed in
      And Mia has a task "Gym" tagged "Health"
      When Mia removes the tag "Health" from "Gym"
      Then "Gym" shows no tags
      And Mia still has the tag "Health"

  # Traces to Glossary 13.7 (tags are used to "categorize and filter tasks"); the draft listed
  # REQ012 here, which is "Delete Task", so it was retagged.
  Rule: Filtering by a tag shows only the tasks with that tag

    @REQ011 @Glossary-13.7 @AT-15
    Scenario: Filtering the task list by one tag
      Given Mia is signed in
      And Mia has a task "Quarterly report" tagged "Work"
      And Mia has a task "Gym" due tomorrow
      When Mia filters her tasks by the tag "Work"
      Then her tasks are listed in this order:
        | title            |
        | Quarterly report |
