import { CommonModule } from '@angular/common';
import { Component } from '@angular/core';
import { RouterModule } from '@angular/router';

@Component({
  selector: 'app-about',
  imports: [CommonModule, RouterModule],
  templateUrl: './about.component.html',
  styleUrl: './about.component.css'
})
export class AboutComponent {

  technologies = [
    {
      title: "Frontend",
      techList: ["Angular CLI", "Tailwind CSS"]
    },
    {
      title: "Backend",
      techList: ["C#", ".NET", "API", "DDD"]
    },
    {
      title: "Database",
      techList: ["MongoDB"]
    },
    {
      title: "Containerization",
      techList: ["Docker"]
    },
    {
      title: "Authentication",
      techList: ["JWT"]
    },
    {
      title: "Email",
      techList: ["SMTP"]
    }
  ];
  
}