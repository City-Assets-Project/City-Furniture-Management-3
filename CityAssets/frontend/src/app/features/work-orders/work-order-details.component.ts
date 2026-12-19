import { Component, inject, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { MaintenanceApi, describeError } from '../maintenance-shared/maintenance-api';
import { MaintenanceAuth } from '../maintenance-shared/maintenance-auth';
import { WorkOrder, EligibleTechnician } from '../maintenance-shared/maintenance-models';
import { availableActions } from '../maintenance-shared/maintenance-rules';

@Component({standalone:true,selector:'app-work-order-details',imports:[CommonModule,ReactiveFormsModule,RouterLink],
  styleUrls:['../maintenance-shared/maintenance.css'],template:`
  <section class="card maintenance"><p class="tag">MAINTENANCE · WORKFLOW</p><h1>Work order details</h1>
    <p class="subtle">{{auth.user()?.fullName}} · {{auth.user()?.role}} · <a routerLink="/maintenance-access">Switch account</a></p>
    <div class="actions"><a class="button" routerLink="/work-orders-list">All orders</a><a class="button" *ngIf="auth.user()?.role === 'Technician'" routerLink="/my-work-orders">My orders</a><button *ngIf="order" (click)="load(order.id)" [disabled]="busy">Refresh</button></div>
    <form *ngIf="!order" class="form-grid" [formGroup]="lookup" (ngSubmit)="load(lookup.controls.id.value)"><label>Order ID<input type="number" min="1" formControlName="id"></label><button [disabled]="lookup.invalid || busy">Open order</button></form>
    <p *ngIf="busy" aria-live="polite">Working…</p><p class="error" role="alert" *ngIf="error">{{error}}</p><p class="success" *ngIf="message" role="status">{{message}}</p>
    <ng-container *ngIf="order as w"><h2>#{{w.id}} · {{w.title}}</h2><div class="actions"><span class="status">{{w.status}}</span><span class="priority">{{w.priority}}</span><span class="status overdue" *ngIf="w.isOverdue">Overdue</span></div><p>{{w.description}}</p>
      <dl class="details"><div><dt>Asset</dt><dd>{{w.assetCode}} · {{w.assetType}}</dd></div><div><dt>Asset status</dt><dd>{{w.assetStatus}}</dd></div><div><dt>Location</dt><dd>{{w.district}}, {{w.street}}</dd></div><div><dt>Inspection</dt><dd>{{w.inspectionId ?? '—'}}</dd></div><div><dt>Created by</dt><dd>{{w.createdByName}}</dd></div><div><dt>Technician</dt><dd>{{w.technicianName || 'Unassigned'}}</dd></div><div><dt>Due date</dt><dd>{{w.dueDate | date:'medium'}}</dd></div><div><dt>Actual cost (JOD)</dt><dd>{{w.actualCost === null ? '—' : (w.actualCost | number:'1.2-2')}}</dd></div></dl>
      <h2>Timeline</h2><ul class="timeline"><li>Created: {{w.createdAt | date:'medium'}}</li><li *ngIf="w.assignedAt">Assigned: {{w.assignedAt | date:'medium'}}</li><li *ngIf="w.startedAt">Started: {{w.startedAt | date:'medium'}}</li><li *ngIf="w.completedAt">Completed: {{w.completedAt | date:'medium'}}</li><li *ngIf="w.verifiedAt">Verified: {{w.verifiedAt | date:'medium'}}</li></ul>
      <p *ngIf="w.reopenReason" class="notice">Reopen reason: {{w.reopenReason}}</p>
      <div class="details" *ngIf="w.beforePhotoUrl || w.afterPhotoUrl"><div *ngIf="w.beforePhotoUrl"><dt>Before repair</dt><img class="photo" [src]="w.beforePhotoUrl" alt="Before repair"></div><div *ngIf="w.afterPhotoUrl"><dt>After repair</dt><img class="photo" [src]="w.afterPhotoUrl" alt="After repair"></div></div>
      <h2>Available actions</h2><p class="notice" *ngIf="!actions.length">No transitions are available for your role and the current state.</p>
      <form *ngIf="can('assign')" class="form-grid" [formGroup]="assignForm" (ngSubmit)="assign()"><label>Eligible technician<select formControlName="technicianId"><option [ngValue]="0">Choose technician</option><option *ngFor="let t of technicians" [ngValue]="t.id">{{t.fullName}}</option></select></label><p *ngIf="!technicians.length">No active technician has the required specialty.</p><button class="primary" [disabled]="busy || assignForm.invalid">Assign</button></form>
      <div class="actions"><button *ngIf="can('start')" class="primary" (click)="transition('start')" [disabled]="busy">Start repair</button><button *ngIf="can('verify')" class="primary" (click)="transition('verify')" [disabled]="busy">Verify repair</button><button *ngIf="can('cancel')" class="danger" (click)="cancel()" [disabled]="busy">Cancel order</button></div>
      <form *ngIf="can('complete')" class="form-grid" [formGroup]="completeForm" (ngSubmit)="complete()"><label>Actual cost (JOD)<input type="number" min="0" step="0.01" formControlName="actualCost"></label><label>After photo (required)<input type="file" accept="image/jpeg,image/png" (change)="upload($event)" [disabled]="busy || uploading"></label><p *ngIf="uploading">Uploading…</p><img class="photo" *ngIf="afterPhotoUrl" [src]="afterPhotoUrl" alt="Uploaded repair photo"><button class="primary" [disabled]="busy || uploading || completeForm.invalid || !afterPhotoUrl">Complete repair</button></form>
      <form *ngIf="can('reopen')" class="form-grid" [formGroup]="reopenForm" (ngSubmit)="reopen()"><label>Reason for reopening<textarea maxlength="1000" formControlName="reason"></textarea></label><button [disabled]="busy || reopenForm.invalid">Reopen order</button></form>
    </ng-container>
  </section>`})
export class WorkOrderDetailsComponent implements OnInit {
  private readonly api=inject(MaintenanceApi);private readonly route=inject(ActivatedRoute);readonly auth=inject(MaintenanceAuth);private readonly fb=inject(FormBuilder);
  readonly lookup=this.fb.nonNullable.group({id:[0,[Validators.required,Validators.min(1)]]});
  readonly assignForm=this.fb.nonNullable.group({technicianId:[0,[Validators.required,Validators.min(1)]]});
  readonly completeForm=this.fb.group({actualCost:[null as number|null,[Validators.required,Validators.min(0)]]});
  readonly reopenForm=this.fb.nonNullable.group({reason:['',[Validators.required,Validators.maxLength(1000)]]});
  order:WorkOrder|null=null;technicians:EligibleTechnician[]=[];afterPhotoUrl:string|null=null;busy=false;uploading=false;error='';message='';
  get actions():string[]{const user=this.auth.user();return this.order && user?availableActions(user.role,this.order.status,this.order.assignedToId===user.id):[];}
  can(action:string):boolean{return this.actions.includes(action);}
  ngOnInit():void{const id=Number(this.route.snapshot.paramMap.get('id') ?? this.route.snapshot.queryParamMap.get('id'));if(id>0){this.lookup.controls.id.setValue(id);void this.load(id);}}
  private async prepare():Promise<void>{this.technicians=[];if(this.order && this.can('assign'))this.technicians=await this.api.technicians(this.order.id);}
  async load(id:number):Promise<void>{if(this.busy || this.uploading || !Number.isInteger(id) || id<1)return;this.busy=true;this.error='';this.message='';this.order=null;this.afterPhotoUrl=null;
    try{this.order=await this.api.order(id);await this.prepare();}catch(error){this.error=describeError(error);}finally{this.busy=false;}}
  async transition(action:string,body:unknown=null):Promise<void>{if(!this.order || !this.can(action) || this.busy || this.uploading)return;this.busy=true;this.error='';this.message='';
    try{this.order=await this.api.transition(this.order.id,action,body);this.message=`Order updated to ${this.order.status}.`;this.assignForm.reset({technicianId:0});this.reopenForm.reset({reason:''});this.completeForm.reset({actualCost:null});this.afterPhotoUrl=null;await this.prepare();}
    catch(error){this.error=describeError(error);}finally{this.busy=false;}}
  async assign():Promise<void>{if(!this.assignForm.invalid)await this.transition('assign',this.assignForm.getRawValue());}
  async complete():Promise<void>{if(!this.completeForm.invalid && this.afterPhotoUrl)await this.transition('complete',{actualCost:this.completeForm.controls.actualCost.value,afterPhotoUrl:this.afterPhotoUrl});}
  async reopen():Promise<void>{if(!this.reopenForm.invalid)await this.transition('reopen',this.reopenForm.getRawValue());}
  async cancel():Promise<void>{if(window.confirm('Cancel this work order and return the asset to Active?'))await this.transition('cancel');}
  async upload(event:Event):Promise<void>{const input=event.target as HTMLInputElement;const file=input.files?.[0];if(!file || this.busy || this.uploading)return;this.uploading=true;this.error='';this.afterPhotoUrl=null;
    try{this.afterPhotoUrl=await this.api.upload(file);}catch(error){this.error=describeError(error);}finally{this.uploading=false;input.value='';}}
}
