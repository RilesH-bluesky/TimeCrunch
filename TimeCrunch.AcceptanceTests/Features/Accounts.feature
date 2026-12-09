@acceptance
Feature: Accounts
  People create an account so that their tasks, goals and journal stay private to them,
  and they can keep their sign-in details up to date.

  Rule: A visitor can create an account with a unique username (REQ001)

    @REQ001 @AT-01
    Scenario: A new visitor creates an account
      Given Mia does not have an account yet
      When Mia creates an account
      Then Mia is signed in and sees her overview

    @REQ001 @AT-02
    Scenario: A username that is already in use is refused
      Given Omar has an account
      When Mia tries to create an account with Omar's username
      Then Mia is told "is already taken"
      And Mia does not have an account

  Rule: Signing in never reveals which detail was wrong (REQ002)

    @REQ002 @AT-03
    Scenario: A registered user signs in
      Given Mia has an account
      When Mia signs in
      Then Mia is signed in and sees her overview

    @REQ002 @AT-04
    Scenario Outline: Wrong sign-in details get the same message
      Given Mia has an account
      When someone signs in with <details>
      Then they are told "Invalid Username or Password"
      And they are not signed in

      Examples:
        | details                             |
        | Mia's username and a wrong password |
        | a username that does not exist      |

  Rule: A user can change their username, password and email address (REQ003-REQ005)

    @REQ003 @AT-05
    Scenario: Changing the username keeps the user's data
      Given Mia is signed in
      And Mia has a task "Read chapter 3" due tomorrow
      When Mia changes her username to an unused one
      Then Mia is greeted by her new username
      And Mia still has the task "Read chapter 3"

    @REQ004 @AT-06
    Scenario: After a password change only the new password works
      Given Mia is signed in
      When Mia changes her password to "N3wPassword"
      Then signing in as Mia with her old password is refused
      And signing in as Mia with "N3wPassword" succeeds

    @REQ005 @AT-07
    Scenario: Changing the email address
      Given Mia is signed in
      When Mia changes her email address to an unused one
      Then Mia's profile shows her new email address
