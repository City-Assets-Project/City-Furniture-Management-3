import { Component, inject, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { MaintenanceApi, describeError } from '../../../shared/maintenance/maintenance-api';
import { MaintenanceAuth } from '../../../shared/maintenance/maintenance-auth';
import { WorkOrder, EligibleTechnician } from '../../../shared/maintenance/maintenance-models';
import { availableActions } from '../../../shared/maintenance/maintenance-rules';

@Component({standalone:true,selector:'app-work-order-details',imports:[CommonModule,ReactiveFormsModule,RouterLink],
  styleUrls:['../../../shared/maintenance/maintenance.css'],templateUrl: './work-order-details.component.html'})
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
