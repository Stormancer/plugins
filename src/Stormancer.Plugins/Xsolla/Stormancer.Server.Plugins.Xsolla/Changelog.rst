=========
Changelog
=========

All notable changes to this project will be documented in this file.

The format is based on `Keep a Changelog <https://keepachangelog.com/en/1.0.0/>`_, except reStructuredText is used instead of Markdown.
Please use only reStructuredText in this file, no Markdown!

This project adheres to semantic versioning.

Unreleased
----------
Added
*****
- Added an authentication handler to check if a player is already registered in the xsolla account linked to the app, and return a jwt auth token to the client.
- Added a configuration option to only allow Xsolla user from specific groups to enter the application.