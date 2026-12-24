# Smart Login

This branch holds the original static sign-up and sign-in pages: HTML, CSS, Bootstrap and vanilla JavaScript, keeping accounts in `localStorage` with the password in plain text.

The current version is an Angular 22 app with its own ASP.NET Core 11 API, which stores the password as a hash and hands out a short-lived token:

- App: https://smart-login-ng.onrender.com
- Code: https://github.com/a7medmano/Smart-Login/tree/angular-api

## Run this branch

Open `index.html`, or serve the folder (`python3 -m http.server`) and open it in a browser. Nothing leaves the browser on this branch.

No tests on this branch; it is kept for reference.
