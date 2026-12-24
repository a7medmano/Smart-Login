var nameInput = document.getElementById("userName");
var emailInput = document.getElementById("userEmail");
var passwordInput = document.getElementById("userPassword");
var emailLoginInput = document.getElementById("user-email-login");
var passwordLoginInput = document.getElementById("user-password-login");
var btnRegister = document.getElementById("btnRegister");
var btnLogin = document.getElementById("btnLogin");
var h1UserName = document.getElementById("h1UserName");

// Every read of the saved accounts goes through here. A corrupt or unreadable store used to throw
// inside a click handler and leave the page looking dead; now it says so and keeps a reference.
function readClients() {
  var raw = null;
  try {
    raw = localStorage.getItem("client");
  } catch (e) {
    ProblemLog.record("signup", "localStorage refused to be read: " + e.message);
    return [];
  }
  if (!raw) return [];
  try {
    var parsed = JSON.parse(raw);
    return Array.isArray(parsed) ? parsed : [];
  } catch (e) {
    var problem = ProblemLog.record("signup", "the saved accounts were unreadable: " + e.message);
    showNotice("Your saved accounts could not be read. Reference " + problem.reference + ".");
    return [];
  }
}

function saveClients(list) {
  try {
    localStorage.setItem("client", JSON.stringify(list));
    return true;
  } catch (e) {
    var problem = ProblemLog.record("signup", "localStorage refused the write: " + e.message);
    showNotice("This browser would not save your account. Reference " + problem.reference + ".");
    return false;
  }
}

function showNotice(text) {
  var target = (btnRegister && btnRegister.nextElementSibling) ||
    (btnLogin && btnLogin.nextElementSibling) ||
    document.getElementById("formNotice");
  if (!target) return;
  target.textContent = text;
  target.classList.remove("text-danger");
  target.classList.add("text-danger");
}

var clients = readClients();

function addClient() {
  if (
    validtionForm(nameInput) &&
    validtionForm(emailInput) &&
    validtionForm(passwordInput) &&
    validData(emailInput)
  ) {
    var client = {
      name: nameInput.value,
      email: emailInput.value,
      password: passwordInput.value,
    };
    clients.push(client);
    if (!saveClients(clients)) return;
    clearForm();
    btnRegister.nextElementSibling.textContent = "Success";
    btnRegister.nextElementSibling.classList.remove("text-danger");
  } else {
    showNotice("Check the name, email and password rules, then try again.");
  }
}

function clearForm() {
  nameInput.value = null;
  emailInput.value = null;
  passwordInput.value = null;
  btnRegister.value = null;
}
if (btnLogin) {
  btnLogin.addEventListener("click", function (e) {
    if (loginClient(emailLoginInput.value, passwordLoginInput.value)) {
      btnLogin.parentElement.setAttribute("href", "home.html");
      try {
        localStorage.setItem("message", "Welcome " + clients[index].name);
      } catch (e) {
        var problem = ProblemLog.record("login", "localStorage refused the write: " + e.message);
        showNotice("Signed in, but this browser would not remember you. Reference " + problem.reference + ".");
      }
    } else {
      // This branch used to be empty: a wrong password did nothing at all and looked like a dead button.
      showNotice("That email and password do not match a saved account.");
    }
  });
}

if (h1UserName) {
  h1UserName.innerHTML = localStorage.getItem("message");
}

if (btnRegister) {
  btnRegister.addEventListener("click", function (e) {
    addClient();
  });
}

var index;
function loginClient(email, password) {
  for (var i = 0; i < clients.length; i++) {
    if (email == clients[i].email && password == clients[i].password) {
      index = i;
      return true;
    }
  }
  return false;
}

function validtionForm(element) {
  var regex = {
    userName: /^[A-Z][a-z]{2,8}(\s[a-z]{3,10})?$/,
    userEmail:
      /^(([^<>()[\]\.,;:\s@\"]+(\.[^<>()[\]\.,;:\s@\"]+)*)|(\".+\"))@(([^<>()[\]\.,;:\s@\"]+\.)+[^<>()[\]\.,;:\s@\"]{2,})$/i,
    userPassword: /^(?=.*[0-9])(?=.*[!@#$%^&*])[a-zA-Z0-9!@#$%^&*]{6,16}$/,
  };

  if (regex[element.id].test(element.value)) {
    return true;
  } else {
    return false;
  }
}

function validData(elemnt) {
  for (var i = 0; i < clients.length; i++) {
    if (elemnt.value == clients[i].email) {
      return false;
    }
  }
  return true;
}
