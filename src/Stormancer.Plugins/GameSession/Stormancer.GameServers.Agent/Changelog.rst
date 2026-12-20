=========
Changelog
=========

All notable changes to this project will be documented in this file.

The format is based on `Keep a Changelog <https://keepachangelog.com/en/1.0.0/>`_, except reStructuredText is used instead of Markdown.
Please use only reStructuredText in this file, no Markdown!

This project adheres to semantic versioning.

Unreleased
----------
Changed
*******
- Improve crash info package creation.
- Update Raknet version
- Do not try downloading an image if the same image is already currently being downloaded.
- Automatically delete latest tag when downloading a new image.
- Logs locally when a container fails to start
- Use Docker.Dotnet.Enhanced instead of Docket.Dotnet because the latest is not maintained anymore.

Added
*****
- Enables preloading docker images according to the app configuration.

Fixed
*****
- Do not dispose the DockerService when we lose connection to Stormancer
- Correctly tracks container shutdown with newer versions of Docker
- Fixed a serialization issue that prevented ContainerStatusUpdate from being processed by backend apps.
- Fixed an issue that would prevent connecting to several applications.

0.5.1.2
----------
Added
*****
- Create server crash reports and store them locally.
- Added APIs and systems to support best region detection.
- Added web API to connect the agent to an application.

Fixed
*****
- Fixed an issue in Stormancer.Client which could prevent reconnections.
- Properly register already running server instances.

0.3.0.8
-------
Changed
*******
- Add support for multiple apps to agents.
- GetStatus now reports the reserved resources on the node.
- Support more than 8Gb of total reservable memory.
- Add code to also reconnect to the serverpools scene on server reconnect.

Fixed
*****
- List containers now returns properly living containers managed by the agent.

0.2.0
-----
Added
*****
- Initial preversion of the agent.
